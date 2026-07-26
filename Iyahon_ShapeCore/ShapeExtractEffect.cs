using BitmapToVector;
using BitmapToVector.SkiaSharp;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using Vortice.DCommon;
using Vortice.Direct2D1;
using Vortice.DXGI;
using Vortice.Mathematics;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Effects;

namespace Iyahon_ShapeCore
{
    public enum TraceTarget { Alpha, Luminance, LuminanceInvert }

    [VideoEffect("ISH 1. シェイプ抽出", ["シェイプISH"], ["Extract", "Shape", "Core"])]
    public class ShapeExtractEffect : VideoEffectBase
    {
        static ShapeExtractEffect()
        {
            RegisterSkiaNativeResolver();
        }

        private static bool _isResolverRegistered = false;

        private static void RegisterSkiaNativeResolver()
        {
            if (_isResolverRegistered) return;
            _isResolverRegistered = true;

            try
            {
                NativeLibrary.SetDllImportResolver(typeof(SKObject).Assembly, (libraryName, assembly, searchPath) =>
                {
                    if (libraryName == "libSkiaSharp")
                    {
                        var pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                        if (!string.IsNullOrEmpty(pluginDir))
                        {
                            string arch = RuntimeInformation.ProcessArchitecture switch
                            {
                                Architecture.X64 => "win-x64",
                                Architecture.X86 => "win-x86",
                                Architecture.Arm64 => "win-arm64",
                                _ => "win-x64"
                            };

                            string dllPath = Path.Combine(pluginDir, "runtimes", arch, "native", "libSkiaSharp.dll");
                            if (File.Exists(dllPath) && NativeLibrary.TryLoad(dllPath, out IntPtr handle))
                            {
                                return handle;
                            }

                            string directPath = Path.Combine(pluginDir, "libSkiaSharp.dll");
                            if (File.Exists(directPath) && NativeLibrary.TryLoad(directPath, out IntPtr handleDirect))
                            {
                                return handleDirect;
                            }
                        }
                    }
                    return IntPtr.Zero;
                });
            }
            catch
            {
                // 無視
            }
        }

        public override string Label => "ISH 1. シェイプ抽出";

        [Display(GroupName = "解析設定", Name = "抽出モード")]
        [EnumComboBox]
        public TraceTarget TraceTarget { get => _traceTarget; set => Set(ref _traceTarget, value); }
        private TraceTarget _traceTarget = TraceTarget.Alpha;

        [Display(GroupName = "解析設定", Name = "閾値")]
        [AnimationSlider("F1", "", 0, 255)]
        public Animation AlphaThreshold { get; } = new Animation(10f, 0f, 255f);

        [Display(GroupName = "頂点削減", Name = "単純化")]
        [AnimationSlider("F3", "", 0.0f, 0.2f)]
        public Animation Simplification { get; } = new Animation(0.0f, 0.0f, 0.5f);

        [Display(GroupName = "頂点削減", Name = "角の許容角度")]
        [AnimationSlider("F0", "°", 0, 90)]
        public Animation CornerThreshold { get; } = new Animation(0, 0, 90);

        public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];
        public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices) => new ShapeExtractProcessor(devices, this);
        protected override IEnumerable<IAnimatable> GetAnimatables() => [AlphaThreshold, Simplification, CornerThreshold];
    }
    internal class ShapeExtractProcessor : IVideoEffectProcessor
    {
        private readonly IGraphicsDevicesAndContext _devices;
        private readonly ShapeExtractEffect _item;
        private ID2D1Image? _input;
        private ID2D1Bitmap1? _cpuReadBitmap;

        public ShapeExtractProcessor(IGraphicsDevicesAndContext devices, ShapeExtractEffect item)
        {
            _devices = devices; _item = item;
        }

        public ID2D1Image Output => _input ?? throw new NullReferenceException("Input is null");
        public void SetInput(ID2D1Image? input) { _input = input; }

        public DrawDescription Update(EffectDescription desc)
        {
            if (_input == null) return desc.DrawDescription;
            var dc = _devices.DeviceContext;
            var frame = desc.ItemPosition.Frame;
            var layer = desc.Layer;

            int threshold = (int)_item.AlphaThreshold.GetValue(frame, desc.ItemDuration.Frame, desc.FPS);
            float simpEpsilon = (float)_item.Simplification.GetValue(frame, desc.ItemDuration.Frame, desc.FPS);
            float cornerDeg = (float)_item.CornerThreshold.GetValue(frame, desc.ItemDuration.Frame, desc.FPS);

            Vortice.RawRectF rawBounds;
            try { rawBounds = dc.GetImageLocalBounds(_input); } catch { return desc.DrawDescription; }
            int width = (int)Math.Ceiling(rawBounds.Right) - (int)Math.Floor(rawBounds.Left);
            int height = (int)Math.Ceiling(rawBounds.Bottom) - (int)Math.Floor(rawBounds.Top);
            if (width <= 0 || height <= 0) return desc.DrawDescription;

            if (_cpuReadBitmap == null || _cpuReadBitmap.PixelSize.Width != width || _cpuReadBitmap.PixelSize.Height != height)
            {
                _cpuReadBitmap?.Dispose();
                _cpuReadBitmap = dc.CreateBitmap(new SizeI(width, height), IntPtr.Zero, 0, new BitmapProperties1(new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied), 96, 96, BitmapOptions.CpuRead | BitmapOptions.CannotDraw));
            }

            using (var localContext = _devices.DeviceContext.Device.CreateDeviceContext(DeviceContextOptions.None))
            using (var gpuBitmap = localContext.CreateBitmap(new SizeI(width, height), new BitmapProperties1(new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied), 96, 96, BitmapOptions.Target)))
            {
                localContext.Target = gpuBitmap;
                localContext.BeginDraw();
                localContext.Clear(new Vortice.Mathematics.Color4(0, 0, 0, 0));
                localContext.DrawImage(_input, new Vector2(-rawBounds.Left, -rawBounds.Top));
                localContext.EndDraw();
                _cpuReadBitmap.CopyFromBitmap(gpuBitmap);
            }

            var map = _cpuReadBitmap.Map(MapOptions.Read);
            try
            {
                using var resultPath = ExtractPath(map, width, height, threshold, _item.TraceTarget, simpEpsilon, cornerDeg);
                // ★ 公開されたShapeManagerにパスを保存
                ShapeManager.SetPath(layer, frame, resultPath);
            }
            finally { _cpuReadBitmap.Unmap(); }

            return desc.DrawDescription;
        }

        private unsafe SKPath ExtractPath(Vortice.Direct2D1.MappedRectangle map, int width, int height, int threshold, TraceTarget traceTarget, float simpEpsilon, float cornerDeg)
        {
            using var bwBitmap = new SKBitmap(width, height, SKColorType.Gray8, SKAlphaType.Opaque);
            byte* srcPtr = (byte*)map.Bits; byte* dstPtr = (byte*)bwBitmap.GetPixels();
            for (int y = 0; y < height; y++)
            {
                byte* srcRow = srcPtr + y * map.Pitch; byte* dstRow = dstPtr + y * bwBitmap.RowBytes;
                for (int x = 0; x < width; x++)
                {
                    byte a = srcRow[x * 4 + 3];
                    bool isShape = false;
                    if (traceTarget == TraceTarget.Alpha) isShape = a > threshold;
                    else
                    {
                        if (a != 0)
                        {
                            int b = srcRow[x * 4 + 0], g = srcRow[x * 4 + 1], r = srcRow[x * 4 + 2];
                            byte luma = (byte)(0.299f * ((r * 255) / a) + 0.587f * ((g * 255) / a) + 0.114f * ((b * 255) / a));
                            isShape = traceTarget == TraceTarget.Luminance ? luma > threshold : luma <= threshold;
                        }
                    }
                    dstRow[x] = isShape ? (byte)0 : (byte)255;
                }
            }

            var paths = PotraceSkiaSharp.Trace(new PotraceParam { AlphaMax = 0.0, OptiCurve = false, OptTolerance = 0.0 }, bwBitmap);
            var finalPath = new SKPath { FillType = SKPathFillType.EvenOdd };

            foreach (var path in paths)
            {
                var subPaths = ExtractSubPaths(path);
                foreach (var sub in subPaths)
                {
                    if (sub.Points.Count < 3) continue;
                    if (SKPoint.Distance(sub.Points[0], sub.Points[^1]) < 0.5f) sub.Points.RemoveAt(sub.Points.Count - 1);

                    float minX = float.MaxValue, minY = float.MaxValue;
                    float maxX = float.MinValue, maxY = float.MinValue;
                    float sumX = 0, sumY = 0;
                    foreach (var p in sub.Points)
                    {
                        sumX += p.X; sumY += p.Y;
                        if (p.X < minX) minX = p.X; if (p.X > maxX) maxX = p.X;
                        if (p.Y < minY) minY = p.Y; if (p.Y > maxY) maxY = p.Y;
                    }
                    SKPoint center = new SKPoint(sumX / sub.Points.Count, sumY / sub.Points.Count);
                    float subRadius = Math.Max(maxX - minX, maxY - minY) / 2f;

                    float epsilon = Math.Max(0.5f, subRadius * simpEpsilon);
                    var shifted = ShiftPoints(sub.Points, center);
                    var simplified = RamerDouglasPeucker(shifted, epsilon);
                    simplified = RemoveStraightLineVertices(simplified, subRadius, cornerDeg);

                    if (simplified.Count > 1 && SKPoint.Distance(simplified[0], simplified[^1]) < 0.5f) simplified.RemoveAt(simplified.Count - 1);
                    if (simplified.Count < 2) continue;

                    var cleanPath = new SKPath();
                    cleanPath.MoveTo(simplified[0]);
                    for (int i = 1; i < simplified.Count; i++) cleanPath.LineTo(simplified[i]);
                    if (sub.Closed) cleanPath.Close();
                    finalPath.AddPath(cleanPath);
                }
            }
            return finalPath;
        }

        private List<SKPoint> ShiftPoints(List<SKPoint> points, SKPoint center)
        {
            float maxD = -1; int maxIdx = 0;
            for (int i = 0; i < points.Count; i++)
            {
                float dx = points[i].X - center.X; float dy = points[i].Y - center.Y;
                float d = dx * dx + dy * dy;
                if (d > maxD) { maxD = d; maxIdx = i; }
            }
            var shifted = new List<SKPoint>(points.Count);
            for (int i = 0; i < points.Count; i++) shifted.Add(points[(maxIdx + i) % points.Count]);
            shifted.Add(shifted[0]);
            return shifted;
        }

        private class SubPath { public List<SKPoint> Points = new List<SKPoint>(); public bool Closed = false; }
        private List<SubPath> ExtractSubPaths(SKPath path)
        {
            var list = new List<SubPath>(); SubPath current = null;
            using var iterator = path.CreateIterator(false); SKPathVerb verb; SKPoint[] pts = new SKPoint[4];
            while ((verb = iterator.Next(pts)) != SKPathVerb.Done)
            {
                if (verb == SKPathVerb.Move) { if (current != null && current.Points.Count > 0) list.Add(current); current = new SubPath(); current.Points.Add(pts[0]); }
                else if (verb == SKPathVerb.Line && current != null) current.Points.Add(pts[1]);
                else if (verb == SKPathVerb.Close && current != null) { current.Closed = true; list.Add(current); current = null; }
            }
            if (current != null && current.Points.Count > 0) list.Add(current);
            return list;
        }

        private List<SKPoint> RemoveStraightLineVertices(List<SKPoint> vertices, float radius, float thresholdDeg)
        {
            if (vertices.Count <= 3) return vertices; var result = new List<SKPoint>(vertices); bool removedAny = true;
            float minDistance = Math.Max(3.0f, radius * 0.05f); float dotThreshold = (float)Math.Cos(thresholdDeg * Math.PI / 180.0);
            while (removedAny && result.Count > 3)
            {
                removedAny = false;
                for (int i = 0; i < result.Count - 1; i++)
                {
                    if (result.Count <= 3) break;
                    int prevIdx = (i - 1 + result.Count) % result.Count; if (prevIdx == result.Count - 1 && result[prevIdx] == result[0]) prevIdx--;
                    int nextIdx = (i + 1) % result.Count; if (nextIdx == 0 && result[nextIdx] == result[^1]) nextIdx = 1;
                    Vector2 v1 = Vector2.Normalize(new Vector2(result[i].X - result[prevIdx].X, result[i].Y - result[prevIdx].Y));
                    Vector2 v2 = Vector2.Normalize(new Vector2(result[nextIdx].X - result[i].X, result[nextIdx].Y - result[i].Y));
                    if (Vector2.Dot(v1, v2) > dotThreshold) { result.RemoveAt(i); removedAny = true; i--; continue; }
                    float distPrev = SKPoint.Distance(result[prevIdx], result[i]); float distNext = SKPoint.Distance(result[i], result[nextIdx]);
                    if (distPrev < minDistance || distNext < minDistance) { result.RemoveAt(i); removedAny = true; i--; }
                }
            }
            return result;
        }

        private List<SKPoint> RamerDouglasPeucker(List<SKPoint> pointList, float epsilon)
        {
            if (pointList.Count < 2) return pointList;
            float dmax = 0; int index = 0, end = pointList.Count - 1;
            for (int i = 1; i < end; i++)
            {
                float area = Math.Abs(0.5f * (pointList[0].X * pointList[end].Y + pointList[end].X * pointList[i].Y + pointList[i].X * pointList[0].Y - pointList[end].X * pointList[0].Y - pointList[i].X * pointList[end].Y - pointList[0].X * pointList[i].Y));
                float bottom = SKPoint.Distance(pointList[0], pointList[end]);
                float d = bottom == 0 ? SKPoint.Distance(pointList[i], pointList[0]) : (area * 2.0f) / bottom;
                if (d > dmax) { index = i; dmax = d; }
            }
            List<SKPoint> resultList;
            if (dmax > epsilon)
            {
                var recResults1 = RamerDouglasPeucker(pointList.GetRange(0, index + 1), epsilon);
                var recResults2 = RamerDouglasPeucker(pointList.GetRange(index, end - index + 1), epsilon);
                recResults1.RemoveAt(recResults1.Count - 1);
                resultList = new List<SKPoint>(recResults1); resultList.AddRange(recResults2);
            }
            else resultList = new List<SKPoint> { pointList[0], pointList[end] };
            return resultList;
        }

        public void ClearInput() { _input = null; }
        public void Dispose() { _cpuReadBitmap?.Dispose(); }
    }
}