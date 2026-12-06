using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UnsignedDirective.Utils
{
    /// Turns PNG files from the mod folder into UI sprites that survive scene changes.
    internal static class SpriteLoader
    {
        private const float PixelsPerUnit = 100f;

        private static readonly ModLogger Log = ModLogger.For("sprites");

        public static Sprite? LoadPng(string path, string name)
        {
            byte[] png;
            try
            {
                png = File.ReadAllBytes(path);
            }
            catch (Exception exception)
            {
                Log.Error($"Could not read {path}: {exception.Message}");
                return null;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            if (!texture.LoadImage(png))
            {
                Log.Error($"{path} is not a PNG the engine can decode.");
                Object.Destroy(texture);
                return null;
            }

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                PixelsPerUnit);

            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;

            return sprite;
        }

        public static void Destroy(Sprite? sprite)
        {
            if (sprite == null) return;

            var texture = sprite.texture;
            Object.DestroyImmediate(sprite);
            if (texture != null) Object.DestroyImmediate(texture);
        }
    }
}
