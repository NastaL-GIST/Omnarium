using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;
using Windows.UI.Xaml.Shapes;
using Omnarium.Models;
using Omnarium.Services;

namespace Omnarium.Pages
{
    public sealed partial class GraphPage : Page
    {
        private List<GraphNode> _nodes;
        private List<GraphEdge> _edges;
        private DispatcherTimer _timer;
        private int _iter;
        private Random _rng = new Random();
        private const int MAX_ITER = 200;
        private const double DRAG_SPRING = 0.06;
        private bool _didInitialFit;

        private double _zoom = 1.0;
        private double _panX, _panY;
        private GraphNode _dragNode;
        private bool _isPanning;

        private List<Line> _lines;
        private List<Ellipse> _circles;
        private List<TextBlock> _labels;
        private bool _uiBuilt;

        private SolidColorBrush _brAccent, _brLink, _brDim, _brEdge, _brLabel;

        public GraphPage()
        {
            this.InitializeComponent();
            _lines = new List<Line>(); _circles = new List<Ellipse>(); _labels = new List<TextBlock>();
            _brAccent = new SolidColorBrush(Color.FromArgb(255, 0, 120, 215));
            _brLink = new SolidColorBrush(Color.FromArgb(255, 100, 100, 100));
            _brDim = new SolidColorBrush(Color.FromArgb(255, 60, 60, 60));
            _brEdge = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255));
            _brLabel = new SolidColorBrush(Color.FromArgb(180, 255, 255, 255));
            try { _brAccent = (SolidColorBrush)Application.Current.Resources["PhoneAccentBrush"]; } catch { }
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            TitleText.Text = Loc.Graph;
            _uiBuilt = false; _didInitialFit = false;
            _panX = 0; _panY = 0; _zoom = 1.0;
            Build(); Start();
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e) { base.OnNavigatedFrom(e); if (_timer != null) _timer.Stop(); }

        private void Build()
        {
            _nodes = new List<GraphNode>(); _edges = new List<GraphEdge>();
            var notes = App.Storage.AllNotes;
            double r = 60 + notes.Count * 12;
            int lc = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                double a = (2 * Math.PI * i) / Math.Max(notes.Count, 1);
                _nodes.Add(new GraphNode
                {
                    Id = notes[i].Id, Title = notes[i].Title,
                    X = r * Math.Cos(a) + (_rng.NextDouble() - 0.5) * 20,
                    Y = r * Math.Sin(a) + (_rng.NextDouble() - 0.5) * 20,
                    LinkCount = notes[i].OutgoingLinks.Count + notes[i].IncomingLinks.Count
                });
            }
            foreach (var n in notes)
                foreach (var lk in n.OutgoingLinks)
                    if (_nodes.Any(x => string.Equals(x.Id, lk, StringComparison.OrdinalIgnoreCase)))
                    { _edges.Add(new GraphEdge { FromId = n.Id, ToId = lk }); lc++; }
            StatsText.Text = _nodes.Count + " / " + lc;
        }

        private void Start()
        {
            _iter = 0;
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(25);
            _timer.Tick += Tick;
            _timer.Start();
        }

        private void Tick(object s, object e)
        {
            if (_nodes.Count == 0) { _timer.Stop(); return; }
            bool dragging = _dragNode != null;

            if (_iter < MAX_ITER || dragging)
            {
                for (int k = 0; k < 2; k++) { _iter++; Physics(); }
            }

            Draw();

            if (_iter >= MAX_ITER && !dragging)
            {
                _timer.Stop();
                if (!_didInitialFit) { _didInitialFit = true; AutoFit(); Draw(); }
            }
        }

        private void Physics()
        {
            double rep = 1500 + _nodes.Count * 150;
            double idealDist = 80 + _nodes.Count * 3;

            for (int i = 0; i < _nodes.Count; i++)
                for (int j = i + 1; j < _nodes.Count; j++)
                {
                    double dx = _nodes[i].X - _nodes[j].X, dy = _nodes[i].Y - _nodes[j].Y;
                    double dSq = dx * dx + dy * dy;
                    if (dSq < 4) { dx = (_rng.NextDouble() - 0.5) * 2; dy = (_rng.NextDouble() - 0.5) * 2; dSq = dx * dx + dy * dy; }
                    double d = Math.Sqrt(dSq);
                    double f = rep / dSq;
                    if (f > 50) f = 50;
                    double fx = (dx / d) * f, fy = (dy / d) * f;
                    if (!_nodes[i].IsDragging) { _nodes[i].Vx += fx; _nodes[i].Vy += fy; }
                    if (!_nodes[j].IsDragging) { _nodes[j].Vx -= fx; _nodes[j].Vy -= fy; }
                }

            foreach (var eg in _edges)
            {
                var a = Find(eg.FromId); var b = Find(eg.ToId);
                if (a == null || b == null) continue;
                double dx = b.X - a.X, dy = b.Y - a.Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d < 0.1) d = 0.1;
                double displacement = d - idealDist;
                double spring;
                if (a.IsDragging || b.IsDragging)
                    spring = DRAG_SPRING;
                else
                    spring = 0.005;
                double f = spring * displacement;
                double fx = (dx / d) * f, fy = (dy / d) * f;
                if (!a.IsDragging) { a.Vx += fx; a.Vy += fy; }
                if (!b.IsDragging) { b.Vx -= fx; b.Vy -= fy; }
            }

            foreach (var n in _nodes)
            {
                if (n.IsDragging) { n.Vx = 0; n.Vy = 0; continue; }
                n.Vx -= n.X * 0.0003;
                n.Vy -= n.Y * 0.0003;
                n.Vx *= 0.7;
                n.Vy *= 0.7;
                double maxV = 15;
                if (n.Vx > maxV) n.Vx = maxV; if (n.Vx < -maxV) n.Vx = -maxV;
                if (n.Vy > maxV) n.Vy = maxV; if (n.Vy < -maxV) n.Vy = -maxV;
                n.X += n.Vx;
                n.Y += n.Vy;
            }
        }

        private void AutoFit()
        {
            if (_nodes.Count == 0) return;
            double mnX = _nodes[0].X, mxX = mnX, mnY = _nodes[0].Y, mxY = mnY;
            for (int i = 1; i < _nodes.Count; i++)
            {
                if (_nodes[i].X < mnX) mnX = _nodes[i].X; if (_nodes[i].X > mxX) mxX = _nodes[i].X;
                if (_nodes[i].Y < mnY) mnY = _nodes[i].Y; if (_nodes[i].Y > mxY) mxY = _nodes[i].Y;
            }
            double w = mxX - mnX + 100, h = mxY - mnY + 100;
            double cw = GraphCanvas.ActualWidth > 0 ? GraphCanvas.ActualWidth : 400;
            double ch = GraphCanvas.ActualHeight > 0 ? GraphCanvas.ActualHeight : 500;
            _zoom = Math.Min(cw / Math.Max(w, 1), ch / Math.Max(h, 1));
            _zoom = Math.Max(0.1, Math.Min(3.0, _zoom));
            _panX = cw / 2 - ((mnX + mxX) / 2) * _zoom;
            _panY = ch / 2 - ((mnY + mxY) / 2) * _zoom;
        }

        private void EnsureUI()
        {
            if (_uiBuilt) return; _uiBuilt = true;
            GraphCanvas.Children.Clear(); _lines.Clear(); _circles.Clear(); _labels.Clear();
            foreach (var eg in _edges) { var ln = new Line { Stroke = _brEdge, StrokeThickness = 1.2 }; _lines.Add(ln); GraphCanvas.Children.Add(ln); }
            for (int i = 0; i < _nodes.Count; i++)
            {
                double sz = 8 + Math.Min(_nodes[i].LinkCount * 3, 16);
                var br = _nodes[i].LinkCount > 3 ? _brAccent : (_nodes[i].LinkCount > 0 ? _brLink : _brDim);
                var el = new Ellipse { Width = sz, Height = sz, Fill = br }; _circles.Add(el); GraphCanvas.Children.Add(el);
            }
            foreach (var nd in _nodes)
            {
                var lb = new TextBlock { Text = nd.Title.Length > 16 ? nd.Title.Substring(0, 16) + ".." : nd.Title, FontSize = 11, Foreground = _brLabel, Opacity = 0 };
                _labels.Add(lb); GraphCanvas.Children.Add(lb);
            }
        }

        private void Draw()
        {
            EnsureUI();
            for (int i = 0; i < _edges.Count; i++)
            {
                var a = Find(_edges[i].FromId); var b = Find(_edges[i].ToId);
                if (a == null || b == null) continue;
                _lines[i].X1 = a.X * _zoom + _panX; _lines[i].Y1 = a.Y * _zoom + _panY;
                _lines[i].X2 = b.X * _zoom + _panX; _lines[i].Y2 = b.Y * _zoom + _panY;
            }
            for (int i = 0; i < _nodes.Count; i++)
            {
                double r = _circles[i].Width / 2;
                Canvas.SetLeft(_circles[i], _nodes[i].X * _zoom + _panX - r);
                Canvas.SetTop(_circles[i], _nodes[i].Y * _zoom + _panY - r);
            }
            bool stable = (_timer == null || !_timer.IsEnabled) && _dragNode == null;
            for (int i = 0; i < _nodes.Count; i++)
            {
                _labels[i].Opacity = stable ? 1 : 0;
                if (stable) { double r = _circles[i].Width / 2; Canvas.SetLeft(_labels[i], _nodes[i].X * _zoom + _panX - 30); Canvas.SetTop(_labels[i], _nodes[i].Y * _zoom + _panY + r + 2); }
            }
        }

        private GraphNode Find(string id)
        { for (int i = 0; i < _nodes.Count; i++) if (string.Equals(_nodes[i].Id, id, StringComparison.OrdinalIgnoreCase)) return _nodes[i]; return null; }

        private GraphNode HitTest(Point pt)
        {
            double best = 30; GraphNode found = null;
            foreach (var n in _nodes)
            { double sx = n.X * _zoom + _panX, sy = n.Y * _zoom + _panY, d = Math.Sqrt((sx - pt.X) * (sx - pt.X) + (sy - pt.Y) * (sy - pt.Y)); if (d < best) { best = d; found = n; } }
            return found;
        }

        private void Canvas_ManipStart(object s, ManipulationStartedRoutedEventArgs e)
        {
            _dragNode = HitTest(e.Position);
            if (_dragNode != null)
            {
                _dragNode.IsDragging = true; _isPanning = false;
                if (_timer != null && !_timer.IsEnabled) _timer.Start();
            }
            else _isPanning = true;
        }

        private void Canvas_ManipDelta(object s, ManipulationDeltaRoutedEventArgs e)
        {
            if (_dragNode != null)
            {
                _dragNode.X += e.Delta.Translation.X / _zoom;
                _dragNode.Y += e.Delta.Translation.Y / _zoom;
                _dragNode.Vx = 0; _dragNode.Vy = 0;
            }
            else if (_isPanning)
            {
                _panX += e.Delta.Translation.X;
                _panY += e.Delta.Translation.Y;
            }
            Draw();
        }

        private void Canvas_ManipEnd(object s, ManipulationCompletedRoutedEventArgs e)
        {
            if (_dragNode != null) { _dragNode.IsDragging = false; _dragNode.Vx = 0; _dragNode.Vy = 0; }
            _dragNode = null; _isPanning = false;
        }

        private void Canvas_Tapped(object s, TappedRoutedEventArgs e)
        { var nd = HitTest(e.GetPosition(GraphCanvas)); if (nd != null) Frame.Navigate(typeof(ViewerPage), nd.Id); }

        private void ZoomIn_Click(object s, RoutedEventArgs e) { ApplyZoom(1.5); }
        private void ZoomOut_Click(object s, RoutedEventArgs e) { ApplyZoom(1.0 / 1.5); }
        private void FitAll_Click(object s, RoutedEventArgs e) { AutoFit(); Draw(); }

        private void ApplyZoom(double factor)
        {
            double cw = GraphCanvas.ActualWidth > 0 ? GraphCanvas.ActualWidth : 400;
            double ch = GraphCanvas.ActualHeight > 0 ? GraphCanvas.ActualHeight : 500;
            double oldZ = _zoom;
            _zoom = Math.Max(0.05, Math.Min(5.0, _zoom * factor));
            _panX = cw / 2 - (cw / 2 - _panX) * (_zoom / oldZ);
            _panY = ch / 2 - (ch / 2 - _panY) * (_zoom / oldZ);
            Draw();
        }

        private void Back_Click(object s, RoutedEventArgs e) { if (Frame.CanGoBack) Frame.GoBack(); }
    }
}
