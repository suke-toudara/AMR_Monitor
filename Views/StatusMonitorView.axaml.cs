using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Markup.Xaml;

namespace AMR_Monitor.Views;

public partial class StatusMonitorView : UserControl
{
    private ScaleTransform? _scaleTransform;
    private TranslateTransform? _translateTransform;
    private Image? _image;
    private double _currentZoom = 1.0;
    private const double ZoomSpeed = 0.1;
    private const double MinZoom = 0.1;
    private const double MaxZoom = 10.0;
    
    private bool _isDragging = false;
    private Point _lastDragPoint;

    public StatusMonitorView()
    {
        InitializeComponent();
        InitializeZoom();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void InitializeZoom()
    {
        _image = this.FindControl<Image>("ZoomableImage");
        
        // TransformGroupを作成
        var transformGroup = new TransformGroup();
        _scaleTransform = new ScaleTransform(1.0, 1.0);
        _translateTransform = new TranslateTransform(0, 0);
        transformGroup.Children.Add(_scaleTransform);
        transformGroup.Children.Add(_translateTransform);
        
        if (_image != null)
        {
            _image.RenderTransform = transformGroup;
            _image.PointerWheelChanged += Image_PointerWheelChanged;
            _image.PointerPressed += Image_PointerPressed;
            _image.PointerMoved += Image_PointerMoved;
            _image.PointerReleased += Image_PointerReleased;
        }
    }

    private void Image_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (_scaleTransform == null || _image == null)
            return;

        // 画像の中央を基準にズーム
        _image.RenderTransformOrigin = new Avalonia.RelativePoint(0.5, 0.5, Avalonia.RelativeUnit.Relative);

        var delta = e.Delta.Y;
        var zoomFactor = delta > 0 ? 1 + ZoomSpeed : 1 - ZoomSpeed;
        var newZoom = Math.Max(MinZoom, Math.Min(MaxZoom, _currentZoom * zoomFactor));

        _currentZoom = newZoom;
        _scaleTransform.ScaleX = _currentZoom;
        _scaleTransform.ScaleY = _currentZoom;

        e.Handled = true;
    }

    private void Image_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_image == null)
            return;

        var properties = e.GetCurrentPoint(_image).Properties;
        if (properties.IsLeftButtonPressed)
        {
            _isDragging = true;
            _lastDragPoint = e.GetPosition(_image.Parent as Visual);
            e.Pointer.Capture(_image);
        }
    }

    private void Image_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_isDragging || _translateTransform == null || _image == null)
            return;

        var currentPoint = e.GetPosition(_image.Parent as Visual);
        var deltaX = currentPoint.X - _lastDragPoint.X;
        var deltaY = currentPoint.Y - _lastDragPoint.Y;

        _translateTransform.X += deltaX;
        _translateTransform.Y += deltaY;

        _lastDragPoint = currentPoint;
    }

    private void Image_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_isDragging)
        {
            _isDragging = false;
            e.Pointer.Capture(null);
        }
    }
}
