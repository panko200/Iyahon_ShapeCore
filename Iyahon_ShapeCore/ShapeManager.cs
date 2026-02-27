using System;
using System.Collections.Generic;
using System.Linq;
using SkiaSharp;

namespace Iyahon_ShapeCore
{
    /// <summary>
    /// 他の拡張プラグイン(Addon)からパスデータを読み書きするための公開APIです。
    /// </summary>
    public static class ShapeManager
    {
        // キー: (レイヤー番号, フレーム番号)
        private static readonly Dictionary<(long, int), SKPath> _pathCache = new();
        private static readonly object _lock = new object();

        /// <summary>
        /// パスデータをマネージャーに保存・上書きします。
        /// </summary>
        public static void SetPath(long layer, int frame, SKPath path)
        {
            lock (_lock)
            {
                var key = (layer, frame);
                if (_pathCache.TryGetValue(key, out var oldPath))
                {
                    oldPath.Dispose();
                }
                // 参照渡しを防ぐためクローンして保存
                _pathCache[key] = new SKPath(path);

                // メモリリーク防止: 現在のフレームから離れたキャッシュを自動削除
                var keysToRemove = _pathCache.Keys.Where(k => Math.Abs(k.Item2 - frame) > 10).ToList();
                foreach (var k in keysToRemove)
                {
                    _pathCache[k].Dispose();
                    _pathCache.Remove(k);
                }
            }
        }

        /// <summary>
        /// マネージャーから現在のパスデータを取得します。
        /// 取得したパスは使用後にDisposeしてください。
        /// </summary>
        public static SKPath? GetPath(long layer, int frame)
        {
            lock (_lock)
            {
                if (_pathCache.TryGetValue((layer, frame), out var path))
                {
                    // 呼び出し側が自由に書き換えられるようクローンを返す
                    return new SKPath(path);
                }
                return null;
            }
        }
    }
}