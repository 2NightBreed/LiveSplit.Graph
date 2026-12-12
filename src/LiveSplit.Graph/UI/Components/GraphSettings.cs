using LiveSplit.Model;
using LiveSplit.Model.Comparisons;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace LiveSplit.UI.Components;

public partial class GraphSettings : UserControl, ICloneable
{
    public float GraphHeight { get; set; }
    public float GraphHeightScaled { get => GraphHeight / 5; set => GraphHeight = value * 5; }
    public float GraphWidth { get; set; }
    public float GraphWidthScaled { get => GraphWidth / 10; set => GraphWidth = value * 10; }
    public int IconSize { get; set; }
    public int EndPointSize { get; set; }
    public int GridlinesThickness { get; set; }
    public int MainGraphThickness { get; set; }

    public Color BehindGraphColor { get; set; }
    public Color AheadGraphColor { get; set; }
    public Color GridlinesColor { get; set; }
    public Color PartialFillColorBehind { get; set; }
    public Color CompleteFillColorBehind { get; set; }
    public Color PartialFillColorAhead { get; set; }
    public Color CompleteFillColorAhead { get; set; }
    public Color GraphColor { get; set; }
    public Color GraphGoldColor { get; set; }
    public Color ShadowsColor { get; set; }
    public Color GraphLinesColor { get; set; }

    public bool IsLiveGraph { get; set; }
    public bool FlipGraph { get; set; }
    public bool ShowBestSegments { get; set; }
    public bool GraphDeltaColor { get; set; }
    public bool GraphDeltaFillColor { get; set; }
    public bool SplitIcons { get; set; }
    public bool LastSubsplitIcons { get; set; }
    public bool GrayscaleIcons { get; set; }
    public bool EndPointDeltaColor { get; set; }

    public LayoutMode Mode { get; set; }

    public string Comparison { get; set; }
    public LiveSplitState CurrentState { get; set; }

    public GraphSettings()
    {
        InitializeComponent();
        GraphHeight = 120;
        trkHeight.ValueChanged += trkHeight_ValueChanged;
        GraphWidth = 180;
        IconSize = 16;
        EndPointSize = 5;
        BehindGraphColor = Color.FromArgb(115, 40, 40);
        AheadGraphColor = Color.FromArgb(40, 115, 52);
        GridlinesColor = Color.FromArgb(0x50, 0x0, 0x0, 0x0);
        PartialFillColorBehind = Color.FromArgb(25, 255, 255, 255);
        CompleteFillColorBehind = Color.FromArgb(50, 255, 255, 255);
        PartialFillColorAhead = Color.FromArgb(25, 255, 255, 255);
        CompleteFillColorAhead = Color.FromArgb(50, 255, 255, 255);
        GraphColor = Color.White;
        GraphGoldColor = Color.FromArgb(216, 175, 31);
        ShadowsColor = Color.FromArgb(0x38, 0x0, 0x0, 0x0);
        GraphLinesColor = Color.White;
        IsLiveGraph = true;
        FlipGraph = false;
        ShowBestSegments = false;
        GraphDeltaColor = false;
        GraphDeltaFillColor = false;
        SplitIcons = false;
        LastSubsplitIcons = false;
        GrayscaleIcons = false;
        EndPointDeltaColor = false;
        Comparison = "Current Comparison";

        nmcIconSize.DataBindings.Add("Value", this, "IconSize", false, DataSourceUpdateMode.OnPropertyChanged);
        nmcEndPointSize.DataBindings.Add("Value", this, "EndPointSize", false, DataSourceUpdateMode.OnPropertyChanged);
        nmcGridlinesThickness.DataBindings.Add("Value", this, "GridlinesThickness", false, DataSourceUpdateMode.OnPropertyChanged);
        nmcMainGraphThickness.DataBindings.Add("Value", this, "MainGraphThickness", false, DataSourceUpdateMode.OnPropertyChanged);
        btnAheadColor.DataBindings.Add("BackColor", this, "AheadGraphColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnBehindColor.DataBindings.Add("BackColor", this, "BehindGraphColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnGridlinesColor.DataBindings.Add("BackColor", this, "GridlinesColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnPartialColorBehind.DataBindings.Add("BackColor", this, "PartialFillColorBehind", false, DataSourceUpdateMode.OnPropertyChanged);
        btnCompleteColorBehind.DataBindings.Add("BackColor", this, "CompleteFillColorBehind", false, DataSourceUpdateMode.OnPropertyChanged);
        btnPartialColorAhead.DataBindings.Add("BackColor", this, "PartialFillColorAhead", false, DataSourceUpdateMode.OnPropertyChanged);
        btnCompleteColorAhead.DataBindings.Add("BackColor", this, "CompleteFillColorAhead", false, DataSourceUpdateMode.OnPropertyChanged);
        btnGraphColor.DataBindings.Add("BackColor", this, "GraphColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnShadowsColor.DataBindings.Add("BackColor", this, "ShadowsColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnSeparatorsColor.DataBindings.Add("BackColor", this, "GraphLinesColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnBestSegmentColor.DataBindings.Add("BackColor", this, "GraphGoldColor", false, DataSourceUpdateMode.OnPropertyChanged);
        chkLiveGraph.DataBindings.Add("Checked", this, "IsLiveGraph", false, DataSourceUpdateMode.OnPropertyChanged);
        chkFlipGraph.DataBindings.Add("Checked", this, "FlipGraph", false, DataSourceUpdateMode.OnPropertyChanged);
        chkShowBestSegments.DataBindings.Add("Checked", this, "ShowBestSegments", false, DataSourceUpdateMode.OnPropertyChanged);
        chkGraphDeltaColor.DataBindings.Add("Checked", this, "GraphDeltaColor", false, DataSourceUpdateMode.OnPropertyChanged);
        chkGraphDeltaFillColor.DataBindings.Add("Checked", this, "GraphDeltaFillColor", false, DataSourceUpdateMode.OnPropertyChanged);
        chkEndPointDeltaColor.DataBindings.Add("Checked", this, "EndPointDeltaColor", false, DataSourceUpdateMode.OnPropertyChanged);
        chkSplitIcons.DataBindings.Add("Checked", this, "SplitIcons", false, DataSourceUpdateMode.OnPropertyChanged);
        chkGrayscaleIcons.DataBindings.Add("Checked", this, "GrayscaleIcons", false, DataSourceUpdateMode.OnPropertyChanged);
        chkLastSubsplitIcons.DataBindings.Add("Checked", this, "LastSubsplitIcons", false, DataSourceUpdateMode.OnPropertyChanged);
        chkShowBestSegments.CheckedChanged += chkShowBestSegments_CheckedChanged;
        cmbComparison.SelectedIndexChanged += cmbComparison_SelectedIndexChanged;
        cmbComparison.DataBindings.Add("SelectedItem", this, "Comparison", false, DataSourceUpdateMode.OnPropertyChanged);
    }

    private void chkShowBestSegments_CheckedChanged(object sender, EventArgs e)
    {
        btnBestSegmentColor.Enabled = lblBestSegmentColor.Enabled = chkShowBestSegments.Checked;
    }

    private void cmbComparison_SelectedIndexChanged(object sender, EventArgs e)
    {
        Comparison = cmbComparison.SelectedItem.ToString();
    }

    private void GraphSettings_Load(object sender, EventArgs e)
    {
        chkShowBestSegments_CheckedChanged(null, null);

        cmbComparison.Items.Clear();
        cmbComparison.Items.Add("Current Comparison");
        cmbComparison.Items.AddRange(CurrentState.Run.Comparisons.Where(x => x is not BestSplitTimesComparisonGenerator.ComparisonName and not NoneComparisonGenerator.ComparisonName).ToArray());
        if (!cmbComparison.Items.Contains(Comparison))
        {
            cmbComparison.Items.Add(Comparison);
        }

        if (Mode == LayoutMode.Vertical)
        {
            trkHeight.DataBindings.Clear();
            GraphHeightScaled = Math.Min(Math.Max(trkHeight.Minimum, GraphHeightScaled), trkHeight.Maximum);
            trkHeight.DataBindings.Add("Value", this, "GraphHeightScaled", false, DataSourceUpdateMode.OnPropertyChanged);
            heightLabel.Text = "Height:";
        }
        else
        {
            trkHeight.DataBindings.Clear();
            GraphHeightScaled = Math.Min(Math.Max(trkHeight.Minimum, GraphHeightScaled), trkHeight.Maximum);
            trkHeight.DataBindings.Add("Value", this, "GraphWidthScaled", false, DataSourceUpdateMode.OnPropertyChanged);
            heightLabel.Text = "Width:";
        }
    }

    public void SetSettings(XmlNode node)
    {
        var element = (XmlElement)node;
        Version version = SettingsHelper.ParseVersion(element["Version"]);

        GraphHeight = SettingsHelper.ParseFloat(element["Height"]);
        GraphWidth = SettingsHelper.ParseFloat(element["Width"]);
        IconSize = SettingsHelper.ParseInt(element["IconSize"], 16);
        EndPointSize = SettingsHelper.ParseInt(element["EndPointSize"], 5);
        GridlinesThickness = SettingsHelper.ParseInt(element["GridlinesThickness"], 2);
        MainGraphThickness = SettingsHelper.ParseInt(element["MainGraphThickness"], 2);
        BehindGraphColor = SettingsHelper.ParseColor(element["BehindGraphColor"]);
        AheadGraphColor = SettingsHelper.ParseColor(element["AheadGraphColor"]);
        GridlinesColor = SettingsHelper.ParseColor(element["GridlinesColor"]);
        FlipGraph = SettingsHelper.ParseBool(element["FlipGraph"], false);
        Comparison = SettingsHelper.ParseString(element["Comparison"], "Current Comparison");
        ShowBestSegments = SettingsHelper.ParseBool(element["ShowBestSegments"], false);
        GraphDeltaColor = SettingsHelper.ParseBool(element["GraphDeltaColor"], false);
        GraphDeltaFillColor = SettingsHelper.ParseBool(element["GraphDeltaFillColor"], false);
        EndPointDeltaColor = SettingsHelper.ParseBool(element["EndPointDeltaColor"], false);
        SplitIcons = SettingsHelper.ParseBool(element["SplitIcons"], false);
        LastSubsplitIcons = SettingsHelper.ParseBool(element["LastSubsplitIcons"], false);
        GrayscaleIcons = SettingsHelper.ParseBool(element["GrayscaleIcons"], false);
        GraphGoldColor = SettingsHelper.ParseColor(element["GraphGoldColor"], Color.Gold);
        GraphColor = SettingsHelper.ParseColor(element["GraphColor"]);
        ShadowsColor = SettingsHelper.ParseColor(element["ShadowsColor"]);
        GraphLinesColor = SettingsHelper.ParseColor(element["GraphLinesColor"]);
        IsLiveGraph = SettingsHelper.ParseBool(element["LiveGraph"]);

        if (version >= new Version(1, 2))
        {
            PartialFillColorBehind = SettingsHelper.ParseColor(element["PartialFillColorBehind"]);
            CompleteFillColorBehind = SettingsHelper.ParseColor(element["CompleteFillColorBehind"]);
            PartialFillColorAhead = SettingsHelper.ParseColor(element["PartialFillColorAhead"]);
            CompleteFillColorAhead = SettingsHelper.ParseColor(element["CompleteFillColorAhead"]);
        }
        else
        {
            PartialFillColorAhead = SettingsHelper.ParseColor(element["PartialFillColor"]);
            PartialFillColorBehind = SettingsHelper.ParseColor(element["PartialFillColor"]);
            CompleteFillColorAhead = SettingsHelper.ParseColor(element["CompleteFillColor"]);
            CompleteFillColorBehind = SettingsHelper.ParseColor(element["CompleteFillColor"]);
        }
    }

    public XmlNode GetSettings(XmlDocument document)
    {
        XmlElement parent = document.CreateElement("Settings");
        CreateSettingsNode(document, parent);
        return parent;
    }

    public int GetSettingsHashCode()
    {
        return CreateSettingsNode(null, null);
    }

    private int CreateSettingsNode(XmlDocument document, XmlElement parent)
    {
        return SettingsHelper.CreateSetting(document, parent, "Version", "1.5") ^
        SettingsHelper.CreateSetting(document, parent, "Height", GraphHeight) ^
        SettingsHelper.CreateSetting(document, parent, "Width", GraphWidth) ^
        SettingsHelper.CreateSetting(document, parent, "IconSize", IconSize) ^
        SettingsHelper.CreateSetting(document, parent, "EndPointSize", EndPointSize) ^
        SettingsHelper.CreateSetting(document, parent, "GridlinesThickness", GridlinesThickness) ^
        SettingsHelper.CreateSetting(document, parent, "MainGraphThickness", MainGraphThickness) ^
        SettingsHelper.CreateSetting(document, parent, "BehindGraphColor", BehindGraphColor) ^
        SettingsHelper.CreateSetting(document, parent, "AheadGraphColor", AheadGraphColor) ^
        SettingsHelper.CreateSetting(document, parent, "GridlinesColor", GridlinesColor) ^
        SettingsHelper.CreateSetting(document, parent, "PartialFillColorBehind", PartialFillColorBehind) ^
        SettingsHelper.CreateSetting(document, parent, "CompleteFillColorBehind", CompleteFillColorBehind) ^
        SettingsHelper.CreateSetting(document, parent, "PartialFillColorAhead", PartialFillColorAhead) ^
        SettingsHelper.CreateSetting(document, parent, "CompleteFillColorAhead", CompleteFillColorAhead) ^
        SettingsHelper.CreateSetting(document, parent, "GraphColor", GraphColor) ^
        SettingsHelper.CreateSetting(document, parent, "ShadowsColor", ShadowsColor) ^
        SettingsHelper.CreateSetting(document, parent, "GraphLinesColor", GraphLinesColor) ^
        SettingsHelper.CreateSetting(document, parent, "LiveGraph", IsLiveGraph) ^
        SettingsHelper.CreateSetting(document, parent, "FlipGraph", FlipGraph) ^
        SettingsHelper.CreateSetting(document, parent, "Comparison", Comparison) ^
        SettingsHelper.CreateSetting(document, parent, "ShowBestSegments", ShowBestSegments) ^
        SettingsHelper.CreateSetting(document, parent, "GraphDeltaColor", GraphDeltaColor) ^
        SettingsHelper.CreateSetting(document, parent, "GraphDeltaFillColor", GraphDeltaFillColor) ^
        SettingsHelper.CreateSetting(document, parent, "EndPointDeltaColor", EndPointDeltaColor) ^
        SettingsHelper.CreateSetting(document, parent, "SplitIcons", SplitIcons) ^
        SettingsHelper.CreateSetting(document, parent, "LastSubsplitIcons", LastSubsplitIcons) ^
        SettingsHelper.CreateSetting(document, parent, "GrayscaleIcons", GrayscaleIcons) ^
        SettingsHelper.CreateSetting(document, parent, "GraphGoldColor", GraphGoldColor);
    }

    public object Clone()
    {
        return new GraphSettings()
        {
            GraphHeight = GraphHeight,
            BehindGraphColor = BehindGraphColor,
            AheadGraphColor = AheadGraphColor,
            GridlinesColor = GridlinesColor,
            PartialFillColorBehind = PartialFillColorBehind,
            CompleteFillColorBehind = CompleteFillColorBehind,
            PartialFillColorAhead = PartialFillColorAhead,
            CompleteFillColorAhead = CompleteFillColorAhead,
            GraphColor = GraphColor,
            ShadowsColor = ShadowsColor,
            GraphLinesColor = GraphLinesColor
        };
    }

    private void ColorButtonClick(object sender, EventArgs e)
    {
        SettingsHelper.ColorButtonClick((Button)sender, this);
    }

    private void chkGraphDeltaColor_CheckedChanged(object sender, EventArgs e)
    {
        label4.Enabled = btnGraphColor.Enabled = !chkGraphDeltaColor.Checked;
        UpdateBestSegmentsDesignerEnabledState();
    }

    private void chkGraphDeltaFillColor_CheckedChanged(object sender, EventArgs e)
    {
        label5.Enabled = btnPartialColorBehind.Enabled = label6.Enabled = btnCompleteColorBehind.Enabled = label9.Enabled = btnPartialColorAhead.Enabled = label10.Enabled = btnCompleteColorAhead.Enabled = !chkGraphDeltaFillColor.Checked;
        UpdateBestSegmentsDesignerEnabledState();
    }

    private void chkSplitIcons_CheckedChanged(object sender, EventArgs e)
    {
        lblIconSize.Enabled = nmcIconSize.Enabled = chkLastSubsplitIcons.Enabled = chkGrayscaleIcons.Enabled = chkSplitIcons.Checked;
    }

    private void chkEndPointDeltaColor_CheckedChanged(object sender, EventArgs e)
    {
        UpdateBestSegmentsDesignerEnabledState();
    }

    private void UpdateBestSegmentsDesignerEnabledState()
    {
        chkShowBestSegments.Enabled = lblBestSegmentColor.Enabled = btnBestSegmentColor.Enabled = chkGraphDeltaColor.Checked || chkGraphDeltaFillColor.Checked || chkEndPointDeltaColor.Checked;
    }

    private void trkHeight_ValueChanged(object sender, EventArgs e)
    {
        heightLabel.Text = $"{"Height:"} {trkHeight.Value}";
    }
}
