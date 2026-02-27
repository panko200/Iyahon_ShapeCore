using SkiaSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Numerics;
using System.Windows.Media;
using Vortice.DCommon;
using Vortice.Direct2D1;
using Vortice.Direct2D1.Effects;
using Vortice.DXGI;
using Vortice.Mathematics;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Effects;

namespace Iyahon_ShapeCore
{
    public enum PaintStyleMode { Fill, Stroke }
    [VideoEffect("ISH 3. 描画: 通常", ["シェイプISH"], ["Render", "Shape", "Core"])]
    public class ShapeRenderEffect : VideoEffectBase
    {
        public override string Label => "ISH 3. 描画: 通常";

        [Display(GroupName = "描画設定", Name = "描画スタイル")]
        [EnumComboBox]
        public PaintStyleMode PaintStyle { get => _paintStyle; set => Set(ref _paintStyle, value); }
        private PaintStyleMode _paintStyle = PaintStyleMode.Fill;

        [Display(GroupName = "描画設定", Name = "線の太さ")]
        [AnimationSlider("F1", "px", 1.0f, 100.0f)]
        public Animation StrokeWidth { get; } = new Animation(5.0f, 1.0f, 500.0f);

        [Display(GroupName = "描画設定", Name = "色")]
        [ColorPicker]
        public System.Windows.Media.Color FillColor { get => _fillColor; set => Set(ref _fillColor, value); }
        private System.Windows.Media.Color _fillColor = System.Windows.Media.Colors.White;

        public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];
        public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices) => new ShapeRenderProcessor(devices, this);
        protected override IEnumerable<IAnimatable> GetAnimatables() => [StrokeWidth];
    }

    internal class ShapeRenderProcessor : IVideoEffectProcessor
    {
        private readonly IGraphicsDevicesAndContext _devices;
        private readonly ShapeRenderEffect _item;
        private ID2D1Image? _input;
        private AffineTransform2D? _mapTransformEffect;
        private ID2D1Bitmap? _outD2DBitmap;
        private ID2D1Image? _transformOutput;
        private bool _isEffectReady = false;

        public ShapeRenderProcessor(IGraphicsDevicesAndContext devices, ShapeRenderEffect item)
        {
            _devices = devices; _item = item;
            _mapTransformEffect = new AffineTransform2D(_devices.DeviceContext);
            _transformOutput = _mapTransformEffect.Output;
        }

        public ID2D1Image Output => (_isEffectReady && _transformOutput != null) ? _transformOutput : (_input ?? throw new NullReferenceException());
        public void SetInput(ID2D1Image? input) { _input = input; }

        public DrawDescription Update(EffectDescription desc)
        {
            _isEffectReady = false;
            if (_input == null) return desc.DrawDescription;

            var dc = _devices.DeviceContext;
            var frame = desc.ItemPosition.Frame;
            var layer = desc.Layer;

            float strokeWidth = (float)_item.StrokeWidth.GetValue(frame, desc.ItemDuration.Frame, desc.FPS);
            var c = _item.FillColor;
            SKColor solidColor = new SKColor(c.R, c.G, c.B, c.A);

            // ★公開されたShapeManagerからパスを取得
            using var path = ShapeManager.GetPath(layer, frame);
            if (path == null) return desc.DrawDescription;

            Vortice.RawRectF rawBounds;
            try { rawBounds = dc.GetImageLocalBounds(_input); } catch { return desc.DrawDescription; }

            int left = (int)Math.Floor(rawBounds.Left);
            int top = (int)Math.Floor(rawBounds.Top);
            int width = (int)Math.Ceiling(rawBounds.Right) - left;
            int height = (int)Math.Ceiling(rawBounds.Bottom) - top;
            if (width <= 0 || height <= 0) return desc.DrawDescription;

            var pathBounds = path.Bounds;
            float minX = Math.Min(0, pathBounds.Left);
            float minY = Math.Min(0, pathBounds.Top);
            float maxX = Math.Max(width, pathBounds.Right);
            float maxY = Math.Max(height, pathBounds.Bottom);

            int pad = (int)Math.Ceiling(strokeWidth) + 10;
            int outW = (int)Math.Ceiling(maxX - minX) + pad * 2;
            int outH = (int)Math.Ceiling(maxY - minY) + pad * 2;

            float offsetX = -minX + pad;
            float offsetY = -minY + pad;

            using var outBitmap = new SKBitmap(outW, outH, SKColorType.Bgra8888, SKAlphaType.Premul);
            using var canvas = new SKCanvas(outBitmap);
            canvas.Clear(SKColors.Transparent);
            canvas.Translate(offsetX, offsetY);

            using var paint = new SKPaint { IsAntialias = true, Color = solidColor, StrokeJoin = SKStrokeJoin.Round, StrokeCap = SKStrokeCap.Round };
            if (_item.PaintStyle == PaintStyleMode.Stroke) { paint.Style = SKPaintStyle.Stroke; paint.StrokeWidth = strokeWidth; }
            else { paint.Style = SKPaintStyle.Fill; }

            canvas.DrawPath(path, paint);

            _outD2DBitmap?.Dispose();
            _outD2DBitmap = dc.CreateBitmap(new SizeI(outW, outH), outBitmap.GetPixels(), outBitmap.RowBytes, new BitmapProperties(new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied)));

            if (_mapTransformEffect != null && _outD2DBitmap != null)
            {
                _mapTransformEffect.SetInput(0, _outD2DBitmap, true);
                _mapTransformEffect.TransformMatrix = Matrix3x2.CreateTranslation(left - offsetX, top - offsetY);
                _isEffectReady = true;
            }

            return desc.DrawDescription;
        }

        public void ClearInput() { _input = null; _isEffectReady = false; _mapTransformEffect?.SetInput(0, null, true); }
        public void Dispose()
        {
            _transformOutput?.Dispose(); _transformOutput = null; _mapTransformEffect?.Dispose(); _mapTransformEffect = null;
            _outD2DBitmap?.Dispose(); _outD2DBitmap = null;
        }
    }
}