using LiveSplit.Model;
using LiveSplit.Options;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LiveSplit.UI.Components;

public class GraphComponent : IComponent
{
    public float PaddingTop => 0f;
    public float PaddingLeft => 0f;
    public float PaddingBottom => 0f;
    public float PaddingRight => 0f;

    public List<TimeSpan?> Deltas { get; set; }
    public TimeSpan? FinalSplit { get; set; }
    public TimeSpan MaxDelta { get; set; }
    public TimeSpan MinDelta { get; set; }

    public bool IsLiveDeltaActive { get; set; }

    public GraphicsCache Cache { get; set; }

    public float VerticalHeight => Settings.GraphHeight;

    public float MinimumWidth => 20;

    public float HorizontalWidth => Settings.GraphWidth;

    public float MinimumHeight => 20;

    public IDictionary<string, Action> ContextMenuControls => null;

    public TimeSpan GraphEdgeValue { get; set; }
    public float GraphEdgeMin { get; set; }
    public GraphSettings Settings { get; set; }
    private readonly Dictionary<Image, Image> _iconShadows = [];
    private Color? _iconShadowsColor;

    public GraphComponent(GraphSettings settings)
    {
        GraphEdgeValue = new TimeSpan(0, 0, 0, 0, 200);
        GraphEdgeMin = 5;
        Settings = settings;
        Cache = new GraphicsCache();
        Deltas = [];
        FinalSplit = TimeSpan.Zero;
        MaxDelta = TimeSpan.Zero;
        MinDelta = TimeSpan.Zero;
    }

    private void DrawGeneral(Graphics g, LiveSplitState state, float width, float height)
    {
        System.Drawing.Drawing2D.Matrix oldMatrix = g.Transform;
        if (Settings.FlipGraph)
        {
            g.ScaleTransform(1, -1);
            g.TranslateTransform(0, -height);
        }

        DrawUnflipped(g, state, width, height);
        g.Transform = oldMatrix;
    }

    private void DrawUnflipped(Graphics g, LiveSplitState state, float width, float height)
    {
        string comparison = Settings.Comparison == "Current Comparison" ? state.CurrentComparison : Settings.Comparison;
        if (!state.Run.Comparisons.Contains(comparison))
        {
            comparison = state.CurrentComparison;
        }

        TimeSpan totalDelta = MinDelta - MaxDelta;

        CalculateMiddleAndGraphEdge(height, totalDelta, out float graphEdge, out float graphHeight, out float middle);

        var brush = new SolidBrush(Settings.GraphColor);
        DrawGreenAndRedGraphPortions(g, width, graphHeight, middle, brush);

        CalculateGridlines(state, width, totalDelta, graphEdge, graphHeight, out double gridValueX, out double gridValueY);

        var pen = new Pen(Settings.GridlinesColor, Settings.GridlinesThickness);
        DrawGridlines(g, width, graphHeight, middle, gridValueX, gridValueY, pen);

        try
        {
            DrawGraph(g, state, width, comparison, totalDelta, graphEdge, graphHeight, middle, brush, pen);
        }
        catch (Exception ex)
        {
            Log.Error(ex);
        }
    }

    private void DrawGraph(Graphics g, LiveSplitState state, float width, string comparison, TimeSpan TotalDelta, float graphEdge, float graphHeight, float middle, SolidBrush brush, Pen pen)
    {
        pen.Width = Settings.MainGraphThickness;
        pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
        pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
        var circleList = new List<PointF>();
        var iconList = new List<Tuple<PointF, Image, int>>();
        if (Deltas.Count > 0)
        {
            float heightOne = graphHeight;
            if (TotalDelta != TimeSpan.Zero)
            {
                heightOne = (float)(((-MaxDelta.TotalMilliseconds) / TotalDelta.TotalMilliseconds
                    * (graphHeight - graphEdge) * 2) + graphEdge);
            }

            float heightTwo = 0;
            float widthOne = 0;
            float widthTwo = 0;
            int y = 0;

            var pointArray = new List<PointF>
            {
                new(0, middle)
            };
            circleList.Add(new PointF(widthOne, heightOne));
            iconList.Add(new Tuple<PointF, Image, int>(new PointF(0, heightOne), null, -1));

            while (y < Deltas.Count)
            {
                while (Deltas[y] == null && y < Deltas.Count - 1)
                {
                    y++;
                }

                if (Deltas[y] != null)
                {
                    CalculateRightSideCoordinates(state, width, TotalDelta, graphEdge, graphHeight, ref heightTwo, ref widthTwo, y);
                    if (!Settings.GraphDeltaFillColor)
                    {
                        DrawFillBeneathGraph(g, TotalDelta, middle, brush, heightOne, heightTwo, widthOne, widthTwo, y, pointArray);
                    }
                    else
                    {
                        DrawSplitColorFill(g, state, comparison, middle, heightOne, heightTwo, widthOne, widthTwo, y);
                    }

                    if (!Settings.SplitIcons)
                    {
                        AddGraphNode(g, circleList, heightTwo, widthTwo, y);
                    }
                    else
                    {
                        AddGraphNode(g, state, iconList, heightTwo, widthTwo, y);
                    }
                    CalculateLeftSideCoordinates(state, width, TotalDelta, graphEdge, graphHeight, ref heightOne, ref widthOne, y);
                }
                else
                {
                    DrawFinalPolygon(g, middle, brush, pointArray);
                }

                y++;
            }

            if (!Settings.SplitIcons)
            {
                DrawCirclesAndLines(g, state, width, comparison, pen, brush, circleList);
            }
            else
            {
                DrawCirclesAndLines(g, state, width, comparison, pen, brush, iconList);
            }
        }
    }

    private void DrawSplitColorFill(Graphics g, LiveSplitState state, string comparison, float middle, float heightOne, float heightTwo, float widthOne, float widthTwo, int y)
    {
        bool isPartial = y == Deltas.Count - 1 && IsLiveDeltaActive;
        Color splitColor = LiveSplitStateHelper.GetSplitColor(state, Deltas[y].Value, y, true, false, comparison, state.CurrentTimingMethod) ?? Settings.GraphColor;
        if (!isPartial && CheckBestSegment(state, y, state.CurrentTimingMethod))
        {
            splitColor = Settings.GraphGoldColor;
        }

        if ((heightOne - middle) * (heightTwo - middle) >= 0)
        {
            if (heightOne == middle && heightTwo == middle)
            {
                return;
            }

            bool isAhead = heightTwo > middle || (heightTwo == middle && heightOne > middle);
            Color fillColor = isPartial
                ? (isAhead ? Settings.PartialFillColorAhead : Settings.PartialFillColorBehind)
                : (isAhead ? Settings.CompleteFillColorAhead : Settings.CompleteFillColorBehind);

            using var brush = new SolidBrush(Color.FromArgb(fillColor.A, splitColor));
            g.FillPolygon(brush, new PointF[]
            {
                new(widthOne, middle),
                new(widthOne, heightOne),
                new(widthTwo, heightTwo),
                new(widthTwo, middle)
            });

            return;
        }

        float ratio = (heightOne - middle) / (heightOne - heightTwo);
        float middleX = widthOne + ((widthTwo - widthOne) * ratio);
        bool firstHalfAhead = heightOne > middle;
        Color firstFillColor = isPartial
            ? (firstHalfAhead ? Settings.PartialFillColorAhead : Settings.PartialFillColorBehind)
            : (firstHalfAhead ? Settings.CompleteFillColorAhead : Settings.CompleteFillColorBehind);
        Color secondFillColor = isPartial
            ? (heightTwo > middle ? Settings.PartialFillColorAhead : Settings.PartialFillColorBehind)
            : (heightTwo > middle ? Settings.CompleteFillColorAhead : Settings.CompleteFillColorBehind);

        using var firstBrush = new SolidBrush(Color.FromArgb(firstFillColor.A, splitColor));
        g.FillPolygon(firstBrush, new PointF[]
        {
            new(widthOne, middle),
            new(widthOne, heightOne),
            new(middleX, middle)
        });

        using var secondBrush = new SolidBrush(Color.FromArgb(secondFillColor.A, splitColor));
        g.FillPolygon(secondBrush, new PointF[]
        {
                new(middleX, middle),
                new(widthTwo, heightTwo),
                new(widthTwo, middle)
        });
    }

    private void DrawCirclesAndLines(Graphics g, LiveSplitState state, float width, string comparison, Pen pen, SolidBrush brush, List<PointF> circleList)
    {
        int i = Deltas.Count - 1;

        circleList.Reverse();
        PointF previousCircle = circleList.FirstOrDefault();
        if (previousCircle != null)
        {
            circleList.RemoveAt(0);
        }

        foreach (PointF circle in circleList)
        {
            while (Deltas[i] == null)
            {
                i--;
            }

            Color graphDeltaColor = Settings.GraphColor;
            Color graphEndPointColor = Settings.GraphColor;
            bool finalDelta = previousCircle.X == width && IsLiveDeltaActive;
            if (Settings.GraphDeltaColor)
            {
                graphDeltaColor = LiveSplitStateHelper.GetSplitColor(state, Deltas[i].Value, i, true, false, comparison, state.CurrentTimingMethod) ?? Settings.GraphColor;
                if (!finalDelta && CheckBestSegment(state, i, state.CurrentTimingMethod))
                {
                    graphDeltaColor = Settings.GraphGoldColor;
                }
            }

            if (Settings.EndPointDeltaColor)
            {
                graphEndPointColor = LiveSplitStateHelper.GetSplitColor(state, Deltas[i].Value, i, true, false, comparison, state.CurrentTimingMethod) ?? Settings.GraphColor;
                if (!finalDelta && CheckBestSegment(state, i, state.CurrentTimingMethod))
                {
                    graphEndPointColor = Settings.GraphGoldColor;
                }
            }

            pen.Color = graphDeltaColor;
            brush.Color = graphEndPointColor;
            DrawLineShadowed(g, pen, previousCircle.X, previousCircle.Y, circle.X, circle.Y, Settings.FlipGraph);
            if (!finalDelta)
            {
                var ellipseSize = Settings.EndPointSize;
                DrawEllipseShadowed(g, brush, previousCircle.X - (ellipseSize / 2f), previousCircle.Y - (ellipseSize / 2f), ellipseSize, ellipseSize, Settings.FlipGraph);
            }

            previousCircle = circle;
            i--;
        }
    }

    private void AddGraphNode(Graphics g, List<PointF> circleList, float heightTwo, float widthTwo, int y)
    {
        circleList.Add(new PointF(widthTwo, heightTwo));
    }

    private void AddGraphNode(Graphics g, LiveSplitState state, List<Tuple<PointF, Image, int>> iconList, float heightTwo, float widthTwo, int y)
    {
        bool isLiveNode = y == Deltas.Count - 1 && IsLiveDeltaActive;
        int splitIndex = isLiveNode ? state.CurrentSplitIndex : y;

        Image icon = null;
        if (splitIndex > -1 && splitIndex < state.Run.Count)
        {
            icon = Settings.LastSubsplitIcons && state.Run[splitIndex].IsLastSubSplit ? state.Run[splitIndex].LastSubsplitIcon : state.Run[splitIndex].Icon;
        }

        iconList.Add(new Tuple<PointF, Image, int>(new PointF(widthTwo, heightTwo), icon, splitIndex));
    }

    private void DrawCirclesAndLines(Graphics g, LiveSplitState state, float width, string comparison, Pen pen, SolidBrush brush, List<Tuple<PointF, Image, int>> iconList)
    {
        int i = Deltas.Count - 1;
        iconList.Reverse();
        Tuple<PointF, Image, int> previousIcon = iconList.FirstOrDefault();
        if (previousIcon != null)
        {
            iconList.RemoveAt(0);
        }

        foreach (Tuple<PointF, Image, int> icon in iconList)
        {
            while (Deltas[i] == null)
            {
                i--;
            }

            Color graphDeltaColor = Settings.GraphColor;
            Color graphEndPointColor = Settings.GraphColor;
            bool finalDelta = previousIcon.Item1.X == width && IsLiveDeltaActive;
            if (Settings.GraphDeltaColor)
            {
                graphDeltaColor = LiveSplitStateHelper.GetSplitColor(state, Deltas[i].Value, i, true, false, comparison, state.CurrentTimingMethod) ?? Settings.GraphColor;
                if (!finalDelta && CheckBestSegment(state, i, state.CurrentTimingMethod))
                {
                    graphDeltaColor = Settings.GraphGoldColor;
                }
            }


            if (Settings.EndPointDeltaColor)
            {
                graphEndPointColor = LiveSplitStateHelper.GetSplitColor(state, Deltas[i].Value, i, true, false, comparison, state.CurrentTimingMethod) ?? Settings.GraphColor;
                if (!finalDelta && CheckBestSegment(state, i, state.CurrentTimingMethod))
                {
                    graphEndPointColor = Settings.GraphGoldColor;
                }
            }

            pen.Color = graphDeltaColor;
            brush.Color = graphEndPointColor;
            DrawLineShadowed(g, pen, previousIcon.Item1.X, previousIcon.Item1.Y, icon.Item1.X, icon.Item1.Y, Settings.FlipGraph);
            if (finalDelta && previousIcon.Item2 != null)
            {
                DrawIcon(g, previousIcon.Item2, previousIcon.Item1.X - 2.5f, previousIcon.Item1.Y - 2.5f, previousIcon.Item3, state);
            }
            else if (!finalDelta)
            {
                if (previousIcon.Item2 != null)
                {
                    DrawIcon(g, previousIcon.Item2, previousIcon.Item1.X - 2.5f, previousIcon.Item1.Y - 2.5f, previousIcon.Item3, state);
                }
                else
                {
                    var ellipseSize = Settings.EndPointSize;
                    DrawEllipseShadowed(g, brush, previousIcon.Item1.X - (ellipseSize / 2f), previousIcon.Item1.Y - (ellipseSize / 2f), ellipseSize, ellipseSize, Settings.FlipGraph);
                }
            }

            previousIcon = icon;
            i--;
        }
    }

    private void DrawIcon(Graphics g, Image icon, float x, float y, int splitIndex, LiveSplitState state)
    {
        var isSplitBehind = splitIndex < state.CurrentSplitIndex;
        var splitIcon = isSplitBehind && Settings.GrayscaleIcons ? LiveSplitStateHelper.ConvertImageToGrayscale(icon) : icon;
        if (icon != null)
        {
            var iconSize = Settings.IconSize;
            if (_iconShadowsColor != Settings.ShadowsColor)
            {
                foreach (Image shadow in _iconShadows.Values)
                {
                    shadow.Dispose();
                }

                _iconShadows.Clear();
                _iconShadowsColor = Settings.ShadowsColor;
            }

            if (!_iconShadows.ContainsKey(icon))
            {
                _iconShadows.Add(icon, IconShadow.Generate(icon, Settings.ShadowsColor, false));
            }

            var shadowSize = iconSize * (5 / 4f);
            var shadowOffset = iconSize / 16f;
            var shadowX = x - (shadowSize / 2f) + shadowOffset;
            var shadowImage = _iconShadows[icon];
            if (Settings.FlipGraph)
            {
                g.DrawImage(shadowImage, shadowX, y + (shadowSize / 2f) - shadowOffset, shadowSize, -shadowSize);
                g.DrawImage(splitIcon, x - (iconSize / 2), y + (iconSize / 2), iconSize, -iconSize);
            }
            else
            {
                g.DrawImage(shadowImage, shadowX, y - (shadowSize / 2f) + shadowOffset, shadowSize, shadowSize);
                g.DrawImage(splitIcon, x - (iconSize / 2), y - (iconSize / 2), iconSize, iconSize);
            }
        }
    }

    private void CalculateLeftSideCoordinates(LiveSplitState state, float width, TimeSpan TotalDelta, float graphEdge, float GraphHeight, ref float heightOne, ref float widthOne, int y)
    {
        heightOne = TotalDelta == TimeSpan.Zero
            ? GraphHeight
            : ((float)((Deltas[y].Value.TotalMilliseconds - MaxDelta.TotalMilliseconds) / TotalDelta.TotalMilliseconds)
                * (GraphHeight - graphEdge) * 2) + graphEdge;

        if (y != Deltas.Count - 1 && state.Run[y].SplitTime[state.CurrentTimingMethod] != null)
        {
            widthOne = (float)(state.Run[y].SplitTime[state.CurrentTimingMethod].Value.TotalMilliseconds / FinalSplit.Value.TotalMilliseconds * width);
        }
    }

    private void CalculateRightSideCoordinates(LiveSplitState state, float width, TimeSpan TotalDelta, float graphEdge, float GraphHeight, ref float heightTwo, ref float widthTwo, int y)
    {
        if (y == Deltas.Count - 1 && IsLiveDeltaActive)
        {
            widthTwo = width;
        }
        else if (state.Run[y].SplitTime[state.CurrentTimingMethod] != null)
        {
            widthTwo = (float)(state.Run[y].SplitTime[state.CurrentTimingMethod].Value.TotalMilliseconds / FinalSplit.Value.TotalMilliseconds * width);
        }

        heightTwo = TotalDelta != TimeSpan.Zero
            ? (float)(((Deltas[y].Value.TotalMilliseconds - MaxDelta.TotalMilliseconds) / TotalDelta.TotalMilliseconds
                * (GraphHeight - graphEdge) * 2) + graphEdge)
            : GraphHeight;
    }

    private void DrawFillBeneathGraph(Graphics g, TimeSpan TotalDelta, float Middle, SolidBrush brush, float heightOne, float heightTwo, float widthOne, float widthTwo, int y, List<PointF> pointArray)
    {
        if ((heightTwo - Middle) / (heightOne - Middle) > 0)
        {
            AddFillOneSide(g, Middle, brush, heightOne, heightTwo, widthOne, widthTwo, y, pointArray);
        }
        else
        {
            float ratio = (heightOne - Middle) / (heightOne - heightTwo);
            if (float.IsNaN(ratio))
            {
                ratio = 0.0f;
            }

            AddFillFirstHalf(g, TotalDelta, Middle, brush, heightOne, widthOne, widthTwo, y, pointArray, ratio);
            AddFillSecondHalf(g, TotalDelta, Middle, brush, heightTwo, widthOne, widthTwo, y, pointArray, ratio);
        }

        if (y == Deltas.Count - 1)
        {
            DrawFinalPolygon(g, Middle, brush, pointArray);
        }
    }

    private void DrawFinalPolygon(Graphics g, float Middle, SolidBrush brush, List<PointF> pointArray)
    {
        pointArray.Add(new PointF(pointArray[^1].X, Middle));
        if (pointArray.Count > 1)
        {
            brush.Color = pointArray[^2].Y > Middle ? Settings.CompleteFillColorAhead : Settings.CompleteFillColorBehind;
            g.FillPolygon(brush, pointArray.ToArray());
        }
    }

    // Adds to the point array the second portion of the fill if the graph goes from ahead to behind or vice versa
    private void AddFillSecondHalf(Graphics g, TimeSpan TotalDelta, float Middle, SolidBrush brush, float heightTwo, float widthOne, float widthTwo, int y, List<PointF> pointArray, float ratio)
    {
        if (y == Deltas.Count - 1 && IsLiveDeltaActive)
        {
            brush.Color = heightTwo > Middle ? Settings.PartialFillColorAhead : Settings.PartialFillColorBehind;
            if (TotalDelta != TimeSpan.Zero)
            {
                g.FillPolygon(brush, new PointF[]
                {
                    new(widthOne+((widthTwo-widthOne)*ratio), Middle),
                    new(widthTwo, heightTwo),
                    new(widthTwo, Middle)
                });
            }
        }
        else
        {
            brush.Color = heightTwo > Middle ? Settings.CompleteFillColorAhead : Settings.CompleteFillColorBehind;
            pointArray.Clear();
            pointArray.Add(new PointF(widthOne + ((widthTwo - widthOne) * ratio), Middle));
            pointArray.Add(new PointF(widthTwo, heightTwo));
        }
    }

    // Adds to the point array the first portion of the fill if the graph goes from ahead to behind or vice versa
    private void AddFillFirstHalf(Graphics g, TimeSpan TotalDelta, float Middle, SolidBrush brush, float heightOne, float widthOne, float widthTwo, int y, List<PointF> pointArray, float ratio)
    {
        if (y == Deltas.Count - 1 && IsLiveDeltaActive)
        {
            brush.Color = heightOne > Middle ? Settings.PartialFillColorAhead : Settings.PartialFillColorBehind;
            if (TotalDelta != TimeSpan.Zero)
            {
                g.FillPolygon(brush, new PointF[]
                {
                    new(widthOne, Middle),
                    new(widthOne, heightOne),
                    new(widthOne+((widthTwo-widthOne)*ratio), Middle)
                });
            }
        }
        else
        {
            pointArray.Add(new PointF(widthOne + ((widthTwo - widthOne) * ratio), Middle));
            brush.Color = heightOne > Middle ? Settings.CompleteFillColorAhead : Settings.CompleteFillColorBehind;
            g.FillPolygon(brush, pointArray.ToArray());
            brush.Color = heightOne > Middle ? Settings.CompleteFillColorAhead : Settings.CompleteFillColorBehind;
        }
    }

    // Adds to the point array the fill under the graph if the current portion of the graph is either completely ahead or completely behind
    private void AddFillOneSide(Graphics g, float Middle, SolidBrush brush, float heightOne, float heightTwo, float widthOne, float widthTwo, int y, List<PointF> pointArray)
    {
        if (y == Deltas.Count - 1 && IsLiveDeltaActive)
        {
            brush.Color = heightTwo > Middle ? Settings.PartialFillColorAhead : Settings.PartialFillColorBehind;
            g.FillPolygon(brush, new PointF[]
            {
                new(widthOne, Middle),
                new(widthOne, heightOne),
                new(widthTwo, heightTwo),
                new(widthTwo, Middle)
            });
        }
        else
        {
            pointArray.Add(new PointF(widthTwo, heightTwo));
        }
    }

    private static void DrawGridlines(Graphics g, float width, float GraphHeight, float Middle, double gridValueX, double gridValueY, Pen pen)
    {
        if (gridValueX > 0)
        {
            for (double x = gridValueX; x < width; x += gridValueX)
            {
                g.DrawLine(pen, (float)x, 0, (float)x, GraphHeight * 2);
            }
        }

        if (gridValueY <= 0 || double.IsNaN(gridValueY) || double.IsInfinity(gridValueY))
        {
            return;
        }

        for (float y = Middle - 1; y > 0; y -= (float)gridValueY)
        {
            g.DrawLine(pen, 0, y, width, y);
        }

        for (float y = Middle; y < GraphHeight * 2; y += (float)gridValueY)
        {
            g.DrawLine(pen, 0, y, width, y);
        }
    }

    private void CalculateMiddleAndGraphEdge(float height, TimeSpan TotalDelta, out float graphEdge, out float graphHeight, out float middle)
    {
        graphEdge = 0;
        graphHeight = height / 2.0f;
        middle = graphHeight;
        if (TotalDelta != TimeSpan.Zero)
        {
            float padding = Settings.SplitIcons ? Settings.IconSize / 2.0f : Settings.EndPointSize / 2.0f;
            float minPadding = Math.Min(GraphEdgeMin + padding, graphHeight);
            float maxContentHeight = Math.Max(0, (graphHeight * 2) - (minPadding * 2));

            double totalDeltaMs = Math.Max(0, -TotalDelta.TotalMilliseconds);
            double smoothnessMs = GraphEdgeValue.TotalMilliseconds;

            graphEdge = (float)((maxContentHeight * smoothnessMs / (totalDeltaMs + (smoothnessMs * 2))) + minPadding);
            middle = (float)((-(MaxDelta.TotalMilliseconds / TotalDelta.TotalMilliseconds) * (graphHeight - graphEdge) * 2) + graphEdge);
        }
    }

    private void CalculateGridlines(LiveSplitState state, float width, TimeSpan TotalDelta, float graphEdge, float graphHeight, out double gridValueX, out double gridValueY)
    {
        if (state.CurrentPhase != TimerPhase.NotRunning && FinalSplit > TimeSpan.Zero)
        {
            gridValueX = 1000;
            while (FinalSplit.Value.TotalMilliseconds / gridValueX > width / 20)
            {
                gridValueX *= 6;
            }

            gridValueX = gridValueX / FinalSplit.Value.TotalMilliseconds * width;
        }
        else
        {
            gridValueX = -1;
        }

        double availableGridHeight = (graphHeight - graphEdge) * 2;
        if (state.CurrentPhase != TimerPhase.NotRunning && TotalDelta < TimeSpan.Zero && availableGridHeight > 1)
        {
            gridValueY = 1000;
            while ((-TotalDelta.TotalMilliseconds) / gridValueY > availableGridHeight / 20)
            {
                gridValueY *= 6;
            }

            gridValueY = gridValueY / (-TotalDelta.TotalMilliseconds) * availableGridHeight;
            if (gridValueY < 1)
            {
                gridValueY = -1;
            }
        }
        else
        {
            gridValueY = -1;
        }
    }

    private void DrawGreenAndRedGraphPortions(Graphics g, float width, float GraphHeight, float Middle, SolidBrush brush)
    {
        brush.Color = Settings.BehindGraphColor;
        g.FillRectangle(brush, 0, 0, width, Middle);
        brush.Color = Settings.AheadGraphColor;
        g.FillRectangle(brush, 0, Middle, width, (GraphHeight * 2) - Middle);
    }

    public bool CheckBestSegment(LiveSplitState state, int splitNumber, TimingMethod method)
    {
        if (Settings.ShowBestSegments)
        {
            return LiveSplitStateHelper.CheckBestSegment(state, splitNumber, method);
        }

        return false;
    }

    public void DrawVertical(Graphics g, LiveSplitState state, float width, Region clipRegion)
    {
        DrawGeneral(g, state, width, VerticalHeight);
    }

    public void DrawHorizontal(Graphics g, LiveSplitState state, float height, Region clipRegion)
    {
        DrawGeneral(g, state, HorizontalWidth, height);
    }

    private void DrawLineShadowed(Graphics g, Pen pen, float x1, float y1, float x2, float y2, bool flipShadow)
    {
        var shadowPen = (Pen)pen.Clone();
        shadowPen.Color = Settings.ShadowsColor;
        if (!flipShadow)
        {
            g.DrawLine(shadowPen, x1 + 1, y1 + 1, x2 + 1, y2 + 1);
            g.DrawLine(shadowPen, x1 + 1, y1 + 2, x2 + 1, y2 + 2);
            g.DrawLine(shadowPen, x1 + 1, y1 + 3, x2 + 1, y2 + 3);
            g.DrawLine(pen, x1, y1, x2, y2);
        }
        else
        {
            g.DrawLine(shadowPen, x1 + 1, y1 - 1, x2 + 1, y2 - 1);
            g.DrawLine(shadowPen, x1 + 1, y1 - 2, x2 + 1, y2 - 2);
            g.DrawLine(shadowPen, x1 + 1, y1 - 3, x2 + 1, y2 - 3);
            g.DrawLine(pen, x1, y1, x2, y2);
        }
    }

    private void DrawEllipseShadowed(Graphics g, Brush brush, float x, float y, float width, float height, bool flipShadow)
    {
        var shadowBrush = new SolidBrush(Settings.ShadowsColor);

        if (!flipShadow)
        {
            g.FillEllipse(shadowBrush, x + 1, y + 1, width, height);
            g.FillEllipse(shadowBrush, x + 1, y + 2, width, height);
            g.FillEllipse(shadowBrush, x + 1, y + 3, width, height);
            g.FillEllipse(brush, x, y, width, height);
        }
        else
        {
            g.FillEllipse(shadowBrush, x + 1, y - 1, width, height);
            g.FillEllipse(shadowBrush, x + 1, y - 2, width, height);
            g.FillEllipse(shadowBrush, x + 1, y - 3, width, height);
            g.FillEllipse(brush, x, y, width, height);
        }
    }

    public string ComponentName => throw new NotImplementedException();

    public Control GetSettingsControl(LayoutMode mode)
    {
        throw new NotSupportedException();
    }

    public System.Xml.XmlNode GetSettings(System.Xml.XmlDocument document)
    {
        throw new NotSupportedException();
    }

    public void SetSettings(System.Xml.XmlNode settings)
    {
        throw new NotSupportedException();
    }

    protected void Calculate(LiveSplitState state)
    {
        string comparison = Settings.Comparison == "Current Comparison" ? state.CurrentComparison : Settings.Comparison;
        if (!state.Run.Comparisons.Contains(comparison))
        {
            comparison = state.CurrentComparison;
        }

        CalculateFinalSplit(state);
        CalculateDeltas(state, comparison);
        CheckLiveSegmentDelta(state, comparison);
    }

    private void CalculateFinalSplit(LiveSplitState state)
    {
        FinalSplit = TimeSpan.Zero;
        if (Settings.IsLiveGraph)
        {
            if (state.CurrentPhase != TimerPhase.NotRunning)
            {
                FinalSplit = state.CurrentTime[state.CurrentTimingMethod] ?? state.CurrentTime.RealTime;
            }
        }
        else
        {
            foreach (ISegment segment in state.Run)
            {
                if (segment.SplitTime[state.CurrentTimingMethod] != null)
                {
                    FinalSplit = segment.SplitTime[state.CurrentTimingMethod];
                }
            }
        }
    }

    private void CalculateDeltas(LiveSplitState state, string comparison)
    {
        Deltas = [];
        MaxDelta = TimeSpan.Zero;
        MinDelta = TimeSpan.Zero;
        for (int x = 0; x < state.Run.Count; x++)
        {
            TimeSpan? time = state.Run[x].SplitTime[state.CurrentTimingMethod] - state.Run[x].Comparisons[comparison][state.CurrentTimingMethod];
            if (time > MaxDelta)
            {
                MaxDelta = time.Value;
            }

            if (time < MinDelta)
            {
                MinDelta = time.Value;
            }

            Deltas.Add(time);
        }
    }

    private void CheckLiveSegmentDelta(LiveSplitState state, string comparison)
    {
        IsLiveDeltaActive = false;
        if (Settings.IsLiveGraph)
        {
            if (state.CurrentPhase is TimerPhase.Running or TimerPhase.Paused)
            {
                TimeSpan? bestSeg = LiveSplitStateHelper.CheckLiveDelta(state, true, comparison, state.CurrentTimingMethod);
                TimeSpan? curSplit = state.Run[state.CurrentSplitIndex].Comparisons[comparison][state.CurrentTimingMethod];
                TimeSpan? curTime = state.CurrentTime[state.CurrentTimingMethod];
                if (bestSeg == null && curSplit != null && curTime - curSplit > MinDelta)
                {
                    bestSeg = curTime - curSplit;
                }

                if (bestSeg != null)
                {
                    if (bestSeg > MaxDelta)
                    {
                        MaxDelta = bestSeg.Value;
                    }

                    if (bestSeg < MinDelta)
                    {
                        MinDelta = bestSeg.Value;
                    }

                    Deltas.Add(bestSeg);
                    IsLiveDeltaActive = true;
                }
            }
        }
    }

    public void Update(IInvalidator invalidator, LiveSplitState state, float width, float height, LayoutMode mode)
    {
        Calculate(state);

        Cache.Restart();
        Cache["FinalSplit"] = FinalSplit.ToString();
        Cache["IsLiveDeltaActive"] = IsLiveDeltaActive;
        Cache["DeltasCount"] = Deltas.Count;
        for (int ind = 0; ind < Deltas.Count; ind++)
        {
            Cache["Deltas" + ind] = Deltas[ind] == null ? "null" : Deltas[ind].ToString();
        }

        if (invalidator != null && Cache.HasChanged)
        {
            invalidator.Invalidate(0, 0, width, height);
        }
    }

    public void Dispose()
    {
        foreach (Image shadow in _iconShadows.Values)
        {
            shadow.Dispose();
        }

        _iconShadows.Clear();
    }
}
