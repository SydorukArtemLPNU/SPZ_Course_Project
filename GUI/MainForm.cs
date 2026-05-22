/*
  V&M Viewer — main form. AIDA64-style tree navigation on the left;
  content area uses a TabControl: Display (property/details + settings forms)
  and Monitor Diagnostics (test-pattern launcher matching the course TZ).
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

using VMViewer.Hardware;
using VMViewer.Hardware.Display;
using VMViewer.Utilities;
using VMViewer.Utilities.Localization;
using VMViewer.Utilities.Reports;

using Timer = System.Windows.Forms.Timer;
using Control = System.Windows.Forms.Control;

namespace VMViewer.GUI {

  public class MainForm : Form {

    // Tag values used on tree nodes — identify which CategoryViews method
    // to invoke when the node is selected. Object payload (the adapter or
    // monitor instance) is stored separately for GPU / Monitor leaf nodes.
    private const string TagComputer = "computer";
    private const string TagAdapters = "adapters";
    private const string TagMonitors = "monitors";
    private const string TagDesktop = "desktop";
    private const string TagModes = "modes";
    private const string TagOpenGl = "opengl";
    private const string TagDirectX = "directx";
    private const string TagVulkan = "vulkan";
    private const string TagSensors = "sensors";
    private const string TagDiagnostics = "diagnostics";
    private const string TagSettings = "settings";

    private readonly PersistentSettings settings;
    private readonly UnitManager unitManager;
    private readonly Computer computer;
    private readonly UpdateVisitor updateVisitor = new UpdateVisitor();

    private SplitContainer mainSplit;
    private TreeView navTree;
    private TabControl mainTabs;
    private TabPage displayTabPage;
    private TabPage diagnosticsTabPage;
    private bool tabUISync;
    private PropertyListView propertyView;
    private Panel contentHost;
    private SensorsDashboardPanel sensorsDashboard;
    private GpuDetailPanel gpuDetailPanel;
    private Panel settingsPanel;
    private Panel diagnosticsPanel;
    private Label breadcrumb;
    private ToolStripStatusLabel statusLabel;
    private StatusStrip statusStrip;
    private ToolStrip toolStrip;

    private TreeNode rootNode;
    private TreeNode adaptersGroupNode;
    private TreeNode monitorsGroupNode;

    private NumericUpDown refreshInterval;
    private ComboBox languageBox, themeBox;
    private Button applySettingsButton;
    private CheckBox autoExpandCheckBox;

    private MainMenu mainMenu;
    private MenuItem fileMenu, helpMenu;
    private MenuItem saveMenuItem, refreshMenuItem, exitMenuItem;
    private MenuItem settingsMenuItem, monitorDiagnosticsMenuItem;
    private MenuItem helpContentsMenuItem, aboutMenuItem;

    private readonly Timer pollTimer;
    private SaveFileDialog saveDialog;
    private string currentSelectionTag;

    public MainForm(PersistentSettings persistentSettings) {
      settings = persistentSettings ?? throw new ArgumentNullException(nameof(persistentSettings));
      unitManager = new UnitManager(settings);

      Icon = LoadAppIcon();
      Width = settings.GetValue("mainForm.Width", 1180);
      Height = settings.GetValue("mainForm.Height", 760);
      // Allow smaller laptops; splitter logic clamps panel minimums to available width.
      MinimumSize = new Size(680, 480);
      StartPosition = FormStartPosition.CenterScreen;
      Font = SystemFonts.MessageBoxFont;

      try {
        computer = new Computer(settings) { GPUEnabled = true };
        computer.HardwareAdded += OnHardwareAdded;
        computer.HardwareRemoved += OnHardwareRemoved;
        computer.Open();

        BuildMenu();
        BuildToolbarAndStatus();
        BuildLayout();
        sensorsDashboard = new SensorsDashboardPanel();
        gpuDetailPanel = new GpuDetailPanel();
        BuildSettingsPanel();
        BuildDiagnosticsPanel();
        ClampBoundsToWorkingAreaOnStartup();
        RebuildNavigationTree();
        SelectInitialNode();
        ApplyLocalizedText();
        ThemeManager.Apply(this);
      } catch (Exception ex) {
        // The constructor runs before Application.Run, so an exception here
        // bypasses Application.ThreadException. Surface it explicitly.
        MessageBox.Show(
          "Initialization failed:" + Environment.NewLine + Environment.NewLine + ex,
          "V&M Viewer — Startup Error",
          MessageBoxButtons.OK, MessageBoxIcon.Error);
        throw;
      }

      LocalizationManager.LanguageChanged += (s, e) => {
        ApplyLocalizedText();
        RebuildNavigationTree();
        SelectInitialNode();
      };
      ThemeManager.ThemeChanged += (s, e) => ThemeManager.Apply(this);

      int intervalMs = Math.Max(1, settings.GetValue("ui.refreshSec", 2)) * 1000;
      pollTimer = new Timer { Interval = intervalMs };
      pollTimer.Tick += (s, e) => TickSensors();
      pollTimer.Enabled = true;

      KeyPreview = true;
      KeyDown += OnGlobalKeyDown;
      FormClosing += OnFormClosing;
    }

    // ============================ Layout =====================================

    private void BuildMenu() {
      mainMenu = new MainMenu();

      fileMenu = new MenuItem();
      saveMenuItem = new MenuItem { Shortcut = Shortcut.CtrlS };
      saveMenuItem.Click += OnSaveReport;
      refreshMenuItem = new MenuItem { Shortcut = Shortcut.F5 };
      refreshMenuItem.Click += (s, e) => RefreshAll();
      exitMenuItem = new MenuItem();
      exitMenuItem.Click += (s, e) => Close();
      fileMenu.MenuItems.Add(saveMenuItem);
      fileMenu.MenuItems.Add(refreshMenuItem);
      fileMenu.MenuItems.Add("-");
      fileMenu.MenuItems.Add(exitMenuItem);

      settingsMenuItem = new MenuItem();
      settingsMenuItem.Click += (s, e) => ShowSettingsPage();
      monitorDiagnosticsMenuItem = new MenuItem();
      monitorDiagnosticsMenuItem.Click += (s, e) => ShowMonitorDiagnosticsPage();

      helpMenu = new MenuItem();
      helpContentsMenuItem = new MenuItem { Shortcut = Shortcut.F1 };
      helpContentsMenuItem.Click += (s, e) => ShowHelp();
      aboutMenuItem = new MenuItem();
      aboutMenuItem.Click += (s, e) => { using (var f = new AboutBox()) f.ShowDialog(this); };
      helpMenu.MenuItems.Add(helpContentsMenuItem);
      helpMenu.MenuItems.Add("-");
      helpMenu.MenuItems.Add(aboutMenuItem);

      mainMenu.MenuItems.Add(fileMenu);
      mainMenu.MenuItems.Add(settingsMenuItem);
      mainMenu.MenuItems.Add(monitorDiagnosticsMenuItem);
      mainMenu.MenuItems.Add(helpMenu);
      Menu = mainMenu;
    }

    private void BuildToolbarAndStatus() {
      // AIDA64-style horizontal toolbar with three primary actions.
      toolStrip = new ToolStrip {
        Dock = DockStyle.Top,
        GripStyle = ToolStripGripStyle.Hidden,
        RenderMode = ToolStripRenderMode.System,
        Stretch = false,
        CanOverflow = true,
        AutoSize = true,
        Padding = new Padding(4)
      };
      var btnReport = new ToolStripButton { Text = "  Report", Tag = "ToolReport" };
      btnReport.Click += OnSaveReport;
      var btnRefresh = new ToolStripButton { Text = "  Refresh (F5)", Tag = "ToolRefresh" };
      btnRefresh.Click += (s, e) => RefreshAll();
      var btnDiag = new ToolStripButton { Text = "  Diagnostics (F2)", Tag = "ToolDiagnostics" };
      btnDiag.Click += (s, e) => LaunchDiagnostics();
      var btnHelp = new ToolStripButton { Text = "  Help (F1)", Tag = "ToolHelp" };
      btnHelp.Click += (s, e) => ShowHelp();
      toolStrip.Items.AddRange(new ToolStripItem[] {
        btnReport, new ToolStripSeparator(), btnRefresh,
        new ToolStripSeparator(), btnDiag,
        new ToolStripSeparator(), btnHelp
      });
      Controls.Add(toolStrip);

      statusStrip = new StatusStrip { Dock = DockStyle.Bottom };
      statusLabel = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
      statusStrip.Items.Add(statusLabel);
      Controls.Add(statusStrip);
    }

    private void BuildLayout() {
      // IMPORTANT:
      // 1) Do NOT set SplitterDistance or large Panel{1,2}MinSize while the
      //    control is still disconnected / pre-layout. Default SplitContainer
      //    width is ~150 px; Panel2MinSize = 360 would require Width >= 521
      //    before the setter succeeds — WinForms throws InvalidOperationException
      //    from SplitContainer.ApplyPanel2MinSize when that cannot be satisfied.
      // 2) Leave min-sizes at WinForms defaults here; clamp and apply desired
      //    mins + saved SplitterDistance on Shown (first paint, real Width).
      mainSplit = new SplitContainer {
        Dock = DockStyle.Fill,
        Orientation = Orientation.Vertical,
        FixedPanel = FixedPanel.Panel1
      };

      mainSplit.Panel1.Padding = new Padding(8, 8, 4, 10);
      mainSplit.Panel2.Padding = new Padding(2, 0, 6, 0);

      navTree = new TreeView {
        Dock = DockStyle.Fill,
        HideSelection = false,
        FullRowSelect = true,
        ShowLines = true,
        ShowRootLines = true,
        Indent = 20,
        ItemHeight = 22,
        Font = new Font("Segoe UI", 9f)
      };
      navTree.AfterSelect += OnNavSelected;
      mainSplit.Panel1.Controls.Add(navTree);

      breadcrumb = new Label {
        Dock = DockStyle.Top,
        Height = 28,
        Font = new Font("Segoe UI", 10f, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(8, 4, 8, 4),
        BackColor = SystemColors.Control,
        AutoEllipsis = true,
        UseMnemonic = false
      };

      contentHost = new Panel {
        Dock = DockStyle.Fill,
        Padding = new Padding(10, 8, 12, 10)
      };
      propertyView = new PropertyListView { Dock = DockStyle.Fill };
      contentHost.Controls.Add(propertyView);

      displayTabPage = new TabPage();
      diagnosticsTabPage = new TabPage();
      displayTabPage.Controls.Add(contentHost);
      mainTabs = new TabControl {
        Dock = DockStyle.Fill,
        Padding = new Point(8, 4),
        Appearance = TabAppearance.Normal
      };
      mainTabs.TabPages.Add(displayTabPage);
      mainTabs.TabPages.Add(diagnosticsTabPage);
      mainTabs.SelectedIndexChanged += OnMainTabsSelected;

      // WinForms applies Dock in reverse Z-order, so any Fill control must be
      // added LAST relative to its Top/Bottom siblings inside the same parent.
      mainSplit.Panel2.Controls.Add(breadcrumb);
      mainSplit.Panel2.Controls.Add(mainTabs);

      Controls.Add(mainSplit);
      Shown += OnFirstShownApplySplitter;
    }

    private bool splitterApplied;

    private void OnFirstShownApplySplitter(object sender, EventArgs e) {
      if (splitterApplied) return;
      if (!TryApplySplitterGeometry()) {
        // Layout not final yet (rare): retry once after the message queue drains.
        BeginInvoke(new Action(() => {
          if (!splitterApplied) TryApplySplitterGeometry();
        }));
      }
    }

    /// <summary>
    /// Sets Panel1/2 minimum sizes and SplitterDistance using saved settings.
    /// All values are clamped so SplitContainer invariants always hold.
    /// Returns true if applied; false if deferred (width not ready).
    /// </summary>
    private bool TryApplySplitterGeometry() {
      if (mainSplit == null) return true;
      int w = mainSplit.Width;
      int sw = mainSplit.SplitterWidth;
      if (w <= sw + 2) return false;

      const int desiredP1Min = 260;
      const int desiredP2Min = 320;

      int maxSum = w - sw;
      int p1Min = Math.Min(desiredP1Min, Math.Max(40, maxSum / 5));
      int p2Min = Math.Min(desiredP2Min, Math.Max(80, maxSum - p1Min));
      if (p1Min + p2Min > maxSum) {
        p2Min = Math.Max(0, maxSum - p1Min);
        if (p1Min + p2Min > maxSum) {
          p1Min = Math.Max(40, maxSum - p2Min);
          if (p1Min + p2Min > maxSum) {
            p2Min = Math.Max(0, maxSum - p1Min);
          }
          if (p1Min + p2Min > maxSum) {
            p1Min = Math.Max(0, maxSum - p2Min);
          }
        }
      }

      try {
        mainSplit.Panel1MinSize = p1Min;
        mainSplit.Panel2MinSize = p2Min;
      } catch (InvalidOperationException) {
        return false;
      }

      try {
        int saved = settings.GetValue("ui.splitterDistance", 300);
        int minD = p1Min;
        int maxD = w - p2Min - sw;
        if (maxD < minD) maxD = minD;
        if (saved < minD) saved = minD;
        if (saved > maxD) saved = maxD;
        mainSplit.SplitterDistance = saved;
        splitterApplied = true;
      } catch {
        // Ignore — user can still drag the splitter manually.
        splitterApplied = true;
      }
      return true;
    }

    private void SelectMainTabDisplay() {
      if (mainTabs == null || displayTabPage == null) return;
      tabUISync = true;
      try {
        mainTabs.SelectedTab = displayTabPage;
      } finally {
        tabUISync = false;
      }
    }

    private void SelectMainTabDiagnostics() {
      if (mainTabs == null || diagnosticsTabPage == null) return;
      tabUISync = true;
      try {
        mainTabs.SelectedTab = diagnosticsTabPage;
      } finally {
        tabUISync = false;
      }
    }

    private void OnMainTabsSelected(object sender, EventArgs e) {
      if (tabUISync || mainTabs == null) return;
      if (mainTabs.SelectedTab == diagnosticsTabPage) {
        currentSelectionTag = TagDiagnostics;
        breadcrumb.Text = Environment.MachineName + "  ›  " +
          L("NavDiagnostics", "Monitor Diagnostics");
        statusLabel.Text = breadcrumb.Text;
        tabUISync = true;
        try {
          navTree.SelectedNode = null;
        } finally {
          tabUISync = false;
        }
      } else if (mainTabs.SelectedTab == displayTabPage) {
        if (string.Equals(currentSelectionTag, TagDiagnostics, StringComparison.Ordinal)) {
          tabUISync = true;
          try {
            if (rootNode != null) navTree.SelectedNode = rootNode;
          } finally {
            tabUISync = false;
          }
        }
      }
    }

    /// <summary>Keeps the saved window geometry within the visible working area.</summary>
    private void ClampBoundsToWorkingAreaOnStartup() {
      Rectangle wa;
      try {
        wa = Screen.GetWorkingArea(this);
      } catch {
        wa = Screen.PrimaryScreen != null
          ? Screen.PrimaryScreen.WorkingArea
          : new Rectangle(0, 0, 1024, 768);
      }
      const int inset = 8;
      int maxW = wa.Width - inset * 2;
      int maxH = wa.Height - inset * 2;
      maxW = Math.Max(maxW, MinimumSize.Width);
      maxH = Math.Max(maxH, MinimumSize.Height);
      int w = Math.Min(Math.Max(Width, MinimumSize.Width), maxW);
      int h = Math.Min(Math.Max(Height, MinimumSize.Height), maxH);
      Location = new Point(
        wa.X + Math.Max(0, wa.Width - w) / 2,
        wa.Y + Math.Max(0, wa.Height - h) / 2);
      Size = new Size(w, h);
    }

    private void BuildSettingsPanel() {
      settingsPanel = new Panel {
        Dock = DockStyle.Fill,
        Padding = new Padding(24),
        AutoScroll = true
      };

      var layout = new TableLayoutPanel {
        Dock = DockStyle.Top,
        AutoSize = true,
        ColumnCount = 2,
        RowCount = 6
      };
      layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240));
      layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
      for (int i = 0; i < 6; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

      var langLabel = new Label {
        AutoSize = true, Tag = "SettingsLanguage",
        TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill
      };
      languageBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
      foreach (var culture in LocalizationManager.SupportedCultures) {
        languageBox.Items.Add(new CultureItem(culture));
      }
      string currentCulture = settings.GetValue(LocalizationManager.SettingKey, "en-US");
      foreach (CultureItem item in languageBox.Items) {
        if (string.Equals(item.Code, currentCulture, StringComparison.OrdinalIgnoreCase)) {
          languageBox.SelectedItem = item; break;
        }
      }

      var themeLabel = new Label {
        AutoSize = true, Tag = "SettingsTheme",
        TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill
      };
      themeBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
      themeBox.Items.Add(new ThemeItem(AppTheme.Light));
      themeBox.Items.Add(new ThemeItem(AppTheme.Dark));
      themeBox.SelectedIndex = ThemeManager.CurrentTheme == AppTheme.Dark ? 1 : 0;

      var refreshLabel = new Label {
        AutoSize = true, Tag = "SettingsAutoRefresh",
        TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill
      };
      refreshInterval = new NumericUpDown {
        Minimum = 1, Maximum = 30,
        Value = Math.Max(1, Math.Min(30, settings.GetValue("ui.refreshSec", 2))),
        Width = 80
      };

      autoExpandCheckBox = new CheckBox {
        Tag = "SettingsAutoExpand", AutoSize = true,
        Checked = settings.GetValue("ui.autoExpand", true)
      };

      applySettingsButton = new Button {
        Tag = "SettingsApply", Width = 140, Height = 30
      };
      applySettingsButton.Click += (s, e) => ApplySettings();

      layout.Controls.Add(langLabel, 0, 0);     layout.Controls.Add(languageBox, 1, 0);
      layout.Controls.Add(themeLabel, 0, 1);    layout.Controls.Add(themeBox, 1, 1);
      layout.Controls.Add(refreshLabel, 0, 2);  layout.Controls.Add(refreshInterval, 1, 2);
      layout.Controls.Add(new Label(), 0, 3);   layout.Controls.Add(autoExpandCheckBox, 1, 3);
      layout.Controls.Add(new Label(), 0, 4);   layout.Controls.Add(applySettingsButton, 1, 4);

      settingsPanel.Controls.Add(layout);
    }

    private void BuildDiagnosticsPanel() {
      diagnosticsPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(32), AutoScroll = true };

      var layout = new TableLayoutPanel {
        Dock = DockStyle.Top,
        ColumnCount = 1,
        RowCount = 3,
        AutoSize = true
      };
      layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
      layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
      layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
      layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

      var heading = new Label {
        Font = new Font("Segoe UI", 16f, FontStyle.Bold),
        AutoSize = true, Tag = "TabDiagnostics"
      };
      var launch = new Button {
        Tag = "DiagLaunch",
        AutoSize = true,
        Padding = new Padding(22, 12, 22, 12),
        Font = new Font("Segoe UI", 11f, FontStyle.Bold),
        Anchor = AnchorStyles.None
      };
      launch.Click += (s, e) => LaunchDiagnostics();
      var buttonHost = new Panel { Dock = DockStyle.Fill, MinimumSize = new Size(100, 64) };
      buttonHost.Layout += (_, __) => {
        launch.Left = Math.Max(6, (buttonHost.ClientSize.Width - launch.Width) / 2);
        launch.Top = Math.Max(2, (buttonHost.ClientSize.Height - launch.Height) / 2);
      };
      buttonHost.Controls.Add(launch);
      var hint = new Label {
        Tag = "DiagHint",
        AutoSize = true,
        Font = new Font("Segoe UI", 10f),
        TextAlign = ContentAlignment.TopLeft
      };

      layout.Controls.Add(heading, 0, 0);
      layout.Controls.Add(buttonHost, 0, 1);
      layout.Controls.Add(hint, 0, 2);
      diagnosticsPanel.Controls.Add(layout);
      diagnosticsPanel.SizeChanged += (_, __) => ResizeDiagnosticsHintText(hint, diagnosticsPanel);
      if (diagnosticsTabPage != null) diagnosticsTabPage.Controls.Add(diagnosticsPanel);
    }

    private static void ResizeDiagnosticsHintText(Label hint, Panel diagnosticsPanel) {
      if (hint == null || diagnosticsPanel == null) return;
      int w = Math.Max(220, diagnosticsPanel.ClientSize.Width -
        diagnosticsPanel.Padding.Horizontal);
      hint.MaximumSize = new Size(w, 0);
    }

    // ============================ Navigation ================================

    private void RebuildNavigationTree() {
      navTree.BeginUpdate();
      navTree.Nodes.Clear();

      rootNode = new TreeNode(Environment.MachineName) {
        Tag = TagComputer, NodeFont = new Font(navTree.Font, FontStyle.Bold)
      };
      navTree.Nodes.Add(rootNode);

      adaptersGroupNode = new TreeNode(L("NavAdapters", "Display Adapters")) { Tag = TagAdapters };
      monitorsGroupNode = new TreeNode(L("NavMonitors", "Monitors")) { Tag = TagMonitors };

      foreach (var a in DisplayAdapters().OrderBy(x => x.Name)) {
        adaptersGroupNode.Nodes.Add(new TreeNode(a.Name) { Tag = a });
      }
      foreach (var m in DisplayMonitors().OrderBy(x => x.Name)) {
        monitorsGroupNode.Nodes.Add(new TreeNode(m.Name) { Tag = m });
      }

      rootNode.Nodes.Add(adaptersGroupNode);
      rootNode.Nodes.Add(monitorsGroupNode);
      rootNode.Nodes.Add(new TreeNode(L("NavDesktop", "Desktop")) { Tag = TagDesktop });
      rootNode.Nodes.Add(new TreeNode(L("NavVideoModes", "Video Modes")) { Tag = TagModes });
      rootNode.Nodes.Add(new TreeNode(L("NavOpenGl", "OpenGL")) { Tag = TagOpenGl });
      rootNode.Nodes.Add(new TreeNode(L("NavDirectX", "DirectX")) { Tag = TagDirectX });
      rootNode.Nodes.Add(new TreeNode(L("NavVulkan", "Vulkan")) { Tag = TagVulkan });
      rootNode.Nodes.Add(new TreeNode(L("NavSensors", "Sensors")) { Tag = TagSensors });

      if (settings.GetValue("ui.autoExpand", true)) {
        rootNode.ExpandAll();
      } else {
        rootNode.Expand();
      }
      navTree.EndUpdate();
    }

    private void SelectInitialNode() {
      navTree.SelectedNode = rootNode;
    }

    private void ShowSettingsPage() {
      navTree.SelectedNode = null;
      SelectMainTabDisplay();
      currentSelectionTag = TagSettings;
      breadcrumb.Text = Environment.MachineName + "  ›  " + L("NavSettings", "Settings");
      SetContent(settingsPanel);
      statusLabel.Text = breadcrumb.Text;
    }

    private void ShowMonitorDiagnosticsPage() {
      navTree.SelectedNode = null;
      SelectMainTabDiagnostics();
      currentSelectionTag = TagDiagnostics;
      breadcrumb.Text = Environment.MachineName + "  ›  " + L("NavDiagnostics", "Monitor Diagnostics");
      statusLabel.Text = breadcrumb.Text;
    }

    private void OnNavSelected(object sender, TreeViewEventArgs e) {
      var node = e.Node;
      if (node == null) return;
      ShowContentFor(node);
    }

    private void ShowContentFor(TreeNode node) {
      if (node == null) return;

      breadcrumb.Text = BuildBreadcrumb(node);

      var adapters = DisplayAdapters().ToList();
      var monitors = DisplayMonitors().ToList();
      var api = DisplayApiProbe.Probe();

      if (node.Tag is DisplayAdapterHardware gpu) {
        SelectMainTabDisplay();
        SetContent(gpuDetailPanel);
        currentSelectionTag = "gpu";
        gpuDetailPanel.Bind(gpu, computer.Hardware);
        statusLabel.Text = gpu.Name;
        return;
      }
      if (node.Tag is MonitorHardware mon) {
        SelectMainTabDisplay();
        SetContent(propertyView);
        currentSelectionTag = "monitor";
        CategoryViews.BuildMonitorView(propertyView, mon);
        statusLabel.Text = mon.Name;
        propertyView.AdjustColumnWidths();
        return;
      }

      string tag = node.Tag as string ?? TagComputer;

      if (string.Equals(tag, TagDiagnostics, StringComparison.Ordinal)) {
        SelectMainTabDiagnostics();
        currentSelectionTag = TagDiagnostics;
        statusLabel.Text = breadcrumb.Text;
        return;
      }

      SelectMainTabDisplay();
      currentSelectionTag = tag;
      switch (tag) {
        case TagComputer:
          SetContent(propertyView);
          CategoryViews.BuildComputerView(propertyView, adapters, monitors, api);
          break;
        case TagAdapters:
          SetContent(propertyView);
          CategoryViews.BuildAdaptersListView(propertyView, adapters);
          break;
        case TagMonitors:
          SetContent(propertyView);
          if (monitors.Count == 0) {
            propertyView.ResetContent();
            var g = propertyView.AddSection(L("NavMonitors", "Monitors"));
            propertyView.AddRow(g, L("FieldStatus", "Status"),
              L("MonitorsNone", "No EDID-enabled monitors detected"));
          } else {
            propertyView.ResetContent();
            var g = propertyView.AddSection(L("NavMonitors", "Monitors"));
            foreach (var m in monitors) {
              var d = m.Descriptor;
              propertyView.AddRow(g, d.DisplayName,
                d.ManufacturerName + ", " +
                (d.PreferredWidth.HasValue && d.PreferredHeight.HasValue
                  ? d.PreferredWidth + "×" + d.PreferredHeight : "—"));
            }
          }
          break;
        case TagDesktop:
          SetContent(propertyView);
          CategoryViews.BuildDesktopView(propertyView, DisplayLayoutEnumerator.Enumerate());
          break;
        case TagModes:
          SetContent(propertyView);
          CategoryViews.BuildVideoModesView(propertyView, DisplayModeEnumerator.EnumerateDevices());
          break;
        case TagOpenGl:
          SetContent(propertyView);
          CategoryViews.BuildOpenGlView(propertyView, api, adapters);
          break;
        case TagDirectX:
          SetContent(propertyView);
          CategoryViews.BuildDirectXView(propertyView, api, adapters);
          break;
        case TagVulkan:
          SetContent(propertyView);
          CategoryViews.BuildVulkanView(propertyView, api);
          break;
        case TagSensors:
          SetContent(sensorsDashboard);
          CategoryViews.BuildSensorsView(sensorsDashboard.SensorsPropertyList,
            adapters, monitors);
          sensorsDashboard.EnsureCatalog(adapters, monitors, computer.Hardware);
          break;
        case TagSettings:
          SetContent(settingsPanel);
          break;
        default:
          SetContent(propertyView);
          CategoryViews.BuildComputerView(propertyView, adapters, monitors, api);
          break;
      }

      if (contentHost.Controls.Count > 0) {
        Control host = contentHost.Controls[0];
        if (ReferenceEquals(host, propertyView))
          propertyView.AdjustColumnWidths();
        else if (ReferenceEquals(host, sensorsDashboard))
          sensorsDashboard.SensorsPropertyList.AdjustColumnWidths();
        else if (ReferenceEquals(host, gpuDetailPanel))
          gpuDetailPanel.PropertyList.AdjustColumnWidths();
      }

      statusLabel.Text = breadcrumb.Text;
    }

    private string BuildBreadcrumb(TreeNode node) {
      var parts = new List<string>();
      var cursor = node;
      while (cursor != null) {
        parts.Insert(0, cursor.Text);
        cursor = cursor.Parent;
      }
      return string.Join("  ›  ", parts);
    }

    private void SetContent(Control c) {
      if (contentHost.Controls.Count == 1 && contentHost.Controls[0] == c) return;
      contentHost.Controls.Clear();
      c.Dock = DockStyle.Fill;
      contentHost.Controls.Add(c);
    }

    // ============================ Live polling ==============================

    private void TickSensors() {
      computer.Accept(updateVisitor);

      // Only refresh views that contain live data; rebuilding the entire
      // property list is cheap but causes flicker on every poll.
      bool displayTabVisible = mainTabs == null || displayTabPage == null ||
        mainTabs.SelectedTab == displayTabPage;
      if (!displayTabVisible) return;

      if (currentSelectionTag == "gpu" && navTree.SelectedNode != null &&
          navTree.SelectedNode.Tag is DisplayAdapterHardware gpu) {
        gpuDetailPanel.Bind(gpu, computer.Hardware);
        gpuDetailPanel.RefreshLive();
      } else if (currentSelectionTag == TagSensors) {
        var adaptersList = DisplayAdapters().ToList();
        var monitorsList = DisplayMonitors().ToList();
        CategoryViews.RefreshSensorsView(sensorsDashboard.SensorsPropertyList,
          adaptersList, monitorsList);
        sensorsDashboard.EnsureCatalog(adaptersList, monitorsList,
          computer.Hardware);
        sensorsDashboard.RefreshChartVisual();
      }
    }

    // ============================ Hardware events ===========================

    private void OnHardwareAdded(IHardware hardware) {
      // Rebuilds the whole tree; cheap (less than 30 nodes).
      if (IsHandleCreated) BeginInvoke((Action)RebuildNavigationTree);
    }

    private void OnHardwareRemoved(IHardware hardware) {
      if (IsHandleCreated) BeginInvoke((Action)RebuildNavigationTree);
    }

    private IEnumerable<DisplayAdapterHardware> DisplayAdapters() {
      foreach (var h in computer.Hardware.OfType<DisplayAdapterHardware>()) yield return h;
    }

    private IEnumerable<MonitorHardware> DisplayMonitors() {
      foreach (var h in computer.Hardware.OfType<MonitorHardware>()) yield return h;
    }

    // ============================ Actions ====================================

    private void ApplySettings() {
      if (languageBox.SelectedItem is CultureItem culture) {
        LocalizationManager.SetCulture(culture.Code, settings);
      }
      if (themeBox.SelectedItem is ThemeItem theme) {
        ThemeManager.Set(theme.Theme, settings);
      }
      settings.SetValue("ui.refreshSec", (int)refreshInterval.Value);
      settings.SetValue("ui.autoExpand", autoExpandCheckBox.Checked);
      pollTimer.Interval = (int)refreshInterval.Value * 1000;
      RefreshAll();
    }

    private void RefreshAll() {
      computer.Reset();
      string preserved = currentSelectionTag;
      RebuildNavigationTree();
      if (string.Equals(preserved, TagSettings, StringComparison.Ordinal)) {
        ShowSettingsPage();
      } else if (string.Equals(preserved, TagDiagnostics, StringComparison.Ordinal)) {
        ShowMonitorDiagnosticsPage();
      } else if (navTree.SelectedNode != null) {
        ShowContentFor(navTree.SelectedNode);
      } else {
        SelectInitialNode();
      }
    }

    private void LaunchDiagnostics() {
      using (var diag = new MonitorDiagnosticsForm()) {
        diag.ShowDialog(this);
      }
    }

    private void ShowHelp() {
      using (var help = new HelpForm()) help.ShowDialog(this);
    }

    private void OnSaveReport(object sender, EventArgs e) {
      if (saveDialog == null) {
        saveDialog = new SaveFileDialog {
          Filter = "Text (*.txt)|*.txt|JSON (*.json)|*.json|HTML (*.html)|*.html|PDF (*.pdf)|*.pdf",
          FileName = "VMViewer.Report",
          DefaultExt = "txt",
          RestoreDirectory = true,
          OverwritePrompt = true
        };
      }

      if (saveDialog.ShowDialog(this) != DialogResult.OK) return;

      ReportData data;
      try {
        data = BuildReport();
      } catch (Exception ex) {
        MessageBox.Show(this, ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        return;
      }

      try {
        switch (saveDialog.FilterIndex) {
          case 1: TxtReportWriter.Write(data, saveDialog.FileName); break;
          case 2: JsonReportWriter.Write(data, saveDialog.FileName); break;
          case 3: HtmlReportWriter.Write(data, saveDialog.FileName); break;
          case 4: PdfReportWriter.Write(data, saveDialog.FileName); break;
        }
        MessageBox.Show(this,
          (Strings.ReportSaved ?? "Report saved:") + "\n" + saveDialog.FileName,
          Strings.AppTitle ?? Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
      } catch (UnauthorizedAccessException uex) {
        MessageBox.Show(this, uex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
      } catch (IOException ioex) {
        MessageBox.Show(this, ioex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
      }
    }

    private ReportData BuildReport() {
      var data = new ReportData {
        ApplicationVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString(),
        OperatingSystem = Environment.OSVersion.ToString(),
        Bitness = IntPtr.Size == 4 ? "32-Bit" : "64-Bit"
      };

      var probe = DisplayApiProbe.Probe();
      data.DirectXVersion = probe.DirectX;
      data.OpenGLVersion = probe.OpenGL;
      data.OpenGLVendor = probe.OpenGLVendor;
      data.OpenGLRenderer = probe.OpenGLRenderer;
      data.OpenGLShadingLanguage = probe.OpenGLShadingLanguage;
      data.VulkanVersion = probe.Vulkan;

      foreach (var h in DisplayAdapters()) {
        var dxgi = h.Dxgi;
        var pci = h.Pci;
        var report = new ReportData.AdapterReport {
          Name = h.Name,
          Vendor = h.Vendor,
          VideoProcessor = h.VideoProcessor,
          DriverVersion = h.DriverVersion,
          DriverDate = h.DriverDate,
          PnpDeviceId = h.PnpDeviceId,
          MemoryType = h.MemoryType,
          CurrentResolution = FormatCurrentMode(h),
          VendorId = pci.HasValue ? pci.VendorId : (dxgi.HasValue ? dxgi.Value.VendorId : (uint?)null),
          DeviceId = pci.HasValue ? pci.DeviceId : (dxgi.HasValue ? dxgi.Value.DeviceId : (uint?)null),
          SubsystemId = pci.HasValue && pci.SubsystemVendor != 0
            ? (pci.SubsystemDevice << 16) | pci.SubsystemVendor : (uint?)null,
          Revision = pci.HasValue ? pci.Revision : (uint?)null,
          FeatureLevel = h.FeatureLevel != null ? h.FeatureLevel.FeatureLevelText : null,
          AdapterCompatibility = h.AdapterCompatibility,
          InfFilename = h.InfFilename,
          InstalledDisplayDrivers = h.InstalledDisplayDrivers,
          VideoArchitecture = h.VideoArchitecture,
          DedicatedVramGb = dxgi.HasValue && dxgi.Value.DedicatedVideoMemoryBytes > 0
            ? dxgi.Value.DedicatedVideoMemoryBytes / (1024.0 * 1024 * 1024) : (double?)null,
          SharedMemoryGb = dxgi.HasValue && dxgi.Value.SharedSystemMemoryBytes > 0
            ? dxgi.Value.SharedSystemMemoryBytes / (1024.0 * 1024 * 1024) : (double?)null
        };

        foreach (var s in h.Sensors) {
          if (s.Name == "Refresh Rate (Hz)" && s.Value.HasValue) {
            report.CurrentRefreshHz = (int)s.Value.Value;
          }
        }
        data.Adapters.Add(report);
      }

      foreach (var h in DisplayMonitors()) {
        var d = h.Descriptor;
        var e = d.Edid;
        var report = new ReportData.MonitorReport {
          Name = d.DisplayName,
          Manufacturer = d.ManufacturerCode,
          ManufacturerName = d.ManufacturerName,
          Serial = d.SerialNumber,
          ProductCode = d.ProductCodeId,
          YearOfManufacture = d.YearOfManufacture,
          WeekOfManufacture = d.WeekOfManufacture,
          PhysicalWidthCm = d.MaxHorizontalCm,
          PhysicalHeightCm = d.MaxVerticalCm,
          DiagonalInches = d.DiagonalInches,
          PreferredResolution = d.PreferredWidth.HasValue && d.PreferredHeight.HasValue
            ? d.PreferredWidth.Value + " x " + d.PreferredHeight.Value : null,
          ConnectionTechnology = d.ConnectionTechnology
        };

        if (e != null) {
          report.InterfaceFromEdid = EdidReader.DescribeInterface(e);
          report.EdidVersion = e.EdidVersion;
          report.ColorBitDepth = e.ColorBitDepth > 0 ? e.ColorBitDepth : (int?)null;
          report.Gamma = e.Gamma > 0 ? e.Gamma : (double?)null;
          report.MinHorizontalKhz = e.MinHorizontalKhz > 0 ? e.MinHorizontalKhz : (int?)null;
          report.MaxHorizontalKhz = e.MaxHorizontalKhz > 0 ? e.MaxHorizontalKhz : (int?)null;
          report.MinVerticalHz = e.MinVerticalHz > 0 ? e.MinVerticalHz : (int?)null;
          report.MaxVerticalHz = e.MaxVerticalHz > 0 ? e.MaxVerticalHz : (int?)null;
          report.MaxPixelClockMhz = e.MaxPixelClockMhz > 0 ? e.MaxPixelClockMhz : (int?)null;
          report.EdidMonitorName = e.MonitorName;
          report.EdidMonitorSerial = e.MonitorSerialString;
          report.DpmsStandby = e.DpmsStandby;
          report.DpmsSuspend = e.DpmsSuspend;
          report.DpmsActiveOff = e.DpmsActiveOff;
          report.SupportsSrgb = e.SupportsSrgb;
        }

        int max = 0;
        foreach (var m in d.SupportedModes) {
          report.SupportedModes.Add(m.ToString());
          if (m.RefreshRate > max) max = m.RefreshRate;
        }
        if (max > 0) report.MaxRefreshHz = max;
        data.Monitors.Add(report);
      }

      foreach (var info in DisplayLayoutEnumerator.Enumerate()) {
        data.MonitorLayout.Add(new ReportData.MonitorLayoutReport {
          DeviceName = info.DeviceName, Left = info.Left, Top = info.Top,
          Width = info.Width, Height = info.Height,
          WorkLeft = info.WorkLeft, WorkTop = info.WorkTop,
          WorkWidth = info.WorkRight - info.WorkLeft,
          WorkHeight = info.WorkBottom - info.WorkTop,
          IsPrimary = info.IsPrimary
        });
      }

      foreach (var device in DisplayModeEnumerator.EnumerateDevices()) {
        var report = new ReportData.DisplayDeviceReport {
          DeviceName = device.DeviceName,
          DeviceString = device.DeviceString,
          IsPrimary = device.IsPrimary,
          CurrentMode = device.CurrentMode.Width + "x" + device.CurrentMode.Height +
            "@" + device.CurrentMode.RefreshRate
        };
        foreach (var m in device.SupportedModes) {
          report.SupportedModes.Add(m.Width + "x" + m.Height + "@" + m.RefreshRate +
            " (" + m.BitsPerPixel + "bpp)");
        }
        data.DisplayDevices.Add(report);
      }

      foreach (var hw in computer.Hardware) {
        foreach (var s in hw.Sensors) {
          data.Sensors.Add(new ReportData.SensorReport {
            Hardware = hw.Name,
            Name = s.Name,
            Type = s.SensorType.ToString(),
            Value = s.Value, Min = s.Min, Max = s.Max,
            Unit = UnitOf(s.SensorType)
          });
        }
      }

      data.Issues = DetectIssues();
      return data;
    }

    private List<ReportData.DiagnosticIssue> DetectIssues() {
      var issues = new List<ReportData.DiagnosticIssue>();
      var displayDevices = DisplayModeEnumerator.EnumerateDevices();

      foreach (var h in DisplayAdapters()) {
        if (h.Name != null && h.Name.IndexOf("Microsoft Basic Display Adapter",
              StringComparison.OrdinalIgnoreCase) >= 0) {
          issues.Add(new ReportData.DiagnosticIssue {
            Severity = "Error",
            Message = Strings.IssueGenericDriver ?? "Generic display driver detected."
          });
        }
        DateTime parsed;
        if (DateTime.TryParseExact(h.DriverDate, "yyyy-MM-dd",
              CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)) {
          if ((DateTime.Now - parsed).TotalDays > 365) {
            issues.Add(new ReportData.DiagnosticIssue {
              Severity = "Warning",
              Message = Strings.IssueDriverOld ?? "Driver is older than 12 months."
            });
          }
        }
      }

      foreach (var device in displayDevices) {
        if (device.CurrentMode.RefreshRate > 0 && device.CurrentMode.RefreshRate < 60) {
          issues.Add(new ReportData.DiagnosticIssue {
            Severity = "Warning",
            Message = (Strings.IssueLowRefresh ?? "Refresh rate below 60 Hz") +
              " (" + device.DeviceString + ")"
          });
        }
        if (device.SupportedModes != null && device.SupportedModes.Count > 0) {
          var best = device.SupportedModes[0];
          if (device.CurrentMode.Width > 0 &&
              (best.Width != device.CurrentMode.Width ||
               best.Height != device.CurrentMode.Height)) {
            issues.Add(new ReportData.DiagnosticIssue {
              Severity = "Info",
              Message = (Strings.IssueNonNativeRes ?? "Current resolution is not native") +
                " (" + device.DeviceString + ")"
            });
          }
        }
      }

      foreach (var h in DisplayMonitors()) {
        var d = h.Descriptor;
        var e = d.Edid;
        if (e == null) {
          issues.Add(new ReportData.DiagnosticIssue {
            Severity = "Warning",
            Message = "Monitor \"" + d.DisplayName + "\": EDID not available (cable/driver issue)"
          });
          continue;
        }
        if (!e.IsDigital) {
          issues.Add(new ReportData.DiagnosticIssue {
            Severity = "Info",
            Message = "Monitor \"" + d.DisplayName +
              "\" is connected via analog VGA — digital link recommended for sharpness"
          });
        }
        if (!e.ChecksumValid) {
          issues.Add(new ReportData.DiagnosticIssue {
            Severity = "Warning",
            Message = "Monitor \"" + d.DisplayName + "\": EDID checksum mismatch"
          });
        }
        if (d.CurrentRefreshRate.HasValue && e.MaxVerticalHz > 0 &&
            d.CurrentRefreshRate.Value > e.MaxVerticalHz) {
          issues.Add(new ReportData.DiagnosticIssue {
            Severity = "Warning",
            Message = "Monitor \"" + d.DisplayName +
              "\" is running at " + d.CurrentRefreshRate.Value +
              " Hz which exceeds EDID-declared max " + e.MaxVerticalHz + " Hz"
          });
        }
        if (e.MaxVerticalHz > 0 && d.CurrentRefreshRate.HasValue &&
            d.CurrentRefreshRate.Value < e.MinVerticalHz && e.MinVerticalHz > 0) {
          issues.Add(new ReportData.DiagnosticIssue {
            Severity = "Warning",
            Message = "Monitor \"" + d.DisplayName +
              "\" refresh " + d.CurrentRefreshRate.Value +
              " Hz is below EDID min " + e.MinVerticalHz + " Hz"
          });
        }
      }
      return issues;
    }

    private static string UnitOf(SensorType type) {
      switch (type) {
        case SensorType.Temperature: return "°C";
        case SensorType.Clock: return "MHz";
        case SensorType.Load: return "%";
        case SensorType.Voltage: return "V";
        case SensorType.Data: return "GB";
        case SensorType.SmallData: return "MB";
        case SensorType.Throughput: return "MB/s";
        case SensorType.Fan: return "RPM";
        case SensorType.Power: return "W";
        case SensorType.Factor: return "";
        default: return type.ToString();
      }
    }

    private static string FormatCurrentMode(DisplayAdapterHardware h) {
      float? w = null, hgt = null, hz = null;
      foreach (var s in h.Sensors) {
        if (s.Name == "Current Width") w = s.Value;
        else if (s.Name == "Current Height") hgt = s.Value;
        else if (s.Name == "Refresh Rate (Hz)") hz = s.Value;
      }
      if (!w.HasValue || !hgt.HasValue) return "—";
      string r = w.Value.ToString("0") + " x " + hgt.Value.ToString("0");
      if (hz.HasValue) r += " @ " + hz.Value.ToString("0") + " Hz";
      return r;
    }

    // ============================ Localization ===============================

    private void ApplyLocalizedText() {
      Text = Strings.AppTitle ?? "V&M Viewer";

      if (displayTabPage != null)
        displayTabPage.Text = L("TabDisplay", "Display");
      if (diagnosticsTabPage != null)
        diagnosticsTabPage.Text = L("TabDiagnostics", "Monitor Diagnostics");

      fileMenu.Text = Strings.MenuFile ?? "&File";
      saveMenuItem.Text = Strings.MenuFileSaveReport ?? "&Save Report...\tCtrl+S";
      refreshMenuItem.Text = Strings.MenuFileRefresh ?? "Refresh\tF5";
      exitMenuItem.Text = Strings.MenuFileExit ?? "E&xit";
      helpMenu.Text = Strings.MenuHelp ?? "&Help";
      helpContentsMenuItem.Text = Strings.MenuHelpContents ?? "Contents\tF1";
      aboutMenuItem.Text = Strings.MenuHelpAbout ?? "&About";
      settingsMenuItem.Text = L("MenuSettings", "&Settings");
      monitorDiagnosticsMenuItem.Text = L("MenuMonitorDiagnostics", "Monitor &Diagnostics");

      foreach (ToolStripItem item in toolStrip.Items) {
        if (item.Tag is string key) {
          string text = Strings.ResourceManager.GetString(key,
            LocalizationManager.CurrentCulture);
          if (!string.IsNullOrEmpty(text)) item.Text = "  " + text;
        }
      }

      foreach (var lbl in EnumerateAllControls(this).OfType<Label>()) {
        if (lbl.Tag is string key) {
          string text = Strings.ResourceManager.GetString(key,
            LocalizationManager.CurrentCulture);
          if (!string.IsNullOrEmpty(text)) lbl.Text = text;
        }
      }
      foreach (var btn in EnumerateAllControls(this).OfType<Button>()) {
        if (btn.Tag is string key) {
          string text = Strings.ResourceManager.GetString(key,
            LocalizationManager.CurrentCulture);
          if (!string.IsNullOrEmpty(text)) btn.Text = text;
        }
      }
      foreach (var cb in EnumerateAllControls(this).OfType<CheckBox>()) {
        if (cb.Tag is string key) {
          string text = Strings.ResourceManager.GetString(key,
            LocalizationManager.CurrentCulture);
          if (!string.IsNullOrEmpty(text)) cb.Text = text;
        }
      }

      propertyView.FieldColumn.Text = L("ColumnField", "Field");
      propertyView.ValueColumn.Text = L("ColumnValue", "Value");
      if (sensorsDashboard != null)
        sensorsDashboard.ApplyLocalizationToLabels();

      RefreshComboDisplay(languageBox);
      RefreshComboDisplay(themeBox);
    }

    private static void RefreshComboDisplay(ComboBox box) {
      if (box == null) return;
      int idx = box.SelectedIndex;
      box.Refresh();
      if (idx >= 0) box.SelectedIndex = idx;
    }

    private static IEnumerable<Control> EnumerateAllControls(Control root) {
      foreach (Control c in root.Controls) {
        yield return c;
        foreach (var sub in EnumerateAllControls(c)) yield return sub;
      }
    }

    private static string L(string key, string fallback) {
      string s = Strings.ResourceManager.GetString(key,
        LocalizationManager.CurrentCulture);
      return string.IsNullOrEmpty(s) ? fallback : s;
    }

    // ============================ Misc =======================================

    private static Icon LoadAppIcon() {
      try {
        var stream = Assembly.GetExecutingAssembly()
          .GetManifestResourceStream("VMViewer.Resources.smallicon.ico");
        return stream != null ? new Icon(stream) : SystemIcons.Application;
      } catch {
        return SystemIcons.Application;
      }
    }

    private void OnGlobalKeyDown(object sender, KeyEventArgs e) {
      if (e.KeyCode == Keys.F2) {
        LaunchDiagnostics();
        e.Handled = true;
      }
    }

    private void OnFormClosing(object sender, FormClosingEventArgs e) {
      if (WindowState != FormWindowState.Minimized) {
        settings.SetValue("mainForm.Width", Bounds.Width);
        settings.SetValue("mainForm.Height", Bounds.Height);
        settings.SetValue("ui.splitterDistance", mainSplit.SplitterDistance);
      }
      pollTimer.Stop();
      computer.Close();
      try {
        settings.Save(Path.ChangeExtension(Application.ExecutablePath, ".config"));
      } catch { /* read-only path is fine for portable usage */ }
    }

    // ============================ Combo item types ==========================

    private class CultureItem {
      public string Code { get; }
      public CultureInfo Culture { get; }
      public CultureItem(CultureInfo culture) {
        Culture = culture;
        Code = culture.Name;
      }
      public override string ToString() {
        return Culture.NativeName + "  [" + Culture.Name + "]";
      }
    }

    private class ThemeItem {
      public AppTheme Theme { get; }
      public ThemeItem(AppTheme theme) { Theme = theme; }
      public override string ToString() {
        return Theme == AppTheme.Dark
          ? (Strings.SettingsThemeDark ?? "Dark")
          : (Strings.SettingsThemeLight ?? "Light");
      }
    }
  }
}
