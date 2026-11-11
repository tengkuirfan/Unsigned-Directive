using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UnsignedDirective.Utils
{
    /// <summary>
    /// Turns PNG files from the mod folder into UI sprites that survive scene changes.
    /// </summary>
    internal static class SpriteLoader
    {
        /// <summary>
        /// UI sprites are laid out by pixel size, so this only has to be non-zero and consistent
        /// with the rest of the UI. 100 is Unity's import default.
        /// </summary>
        private const float PixelsPerUnit = 100f;

        private static readonly ModLogger Log = ModLogger.For("sprites");

        /// <summary>
        /// Decode <paramref name="path"/> into a sprite named <paramref name="name"/>.
        /// Never throws; logs and returns null on any failure.
        /// </summary>
        /// <remarks>
        /// The sprite and its texture are HideAndDontSave, which Unity never cleans up on its own.
        /// Release them with <see cref="Destroy"/>.
        /// </remarks>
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

            // 2x2 is a placeholder: LoadImage resizes the texture to the PNG's real dimensions.
            // no mipmaps because UI art is drawn at roughly its native size;
            // not linear because the artwork is authored in sRGB like every other UI sprite.
            Texture2D texture = new(2, 2, TextureFormat.RGBA32, false, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,

                // runtime-created textures are fair game for Resources.UnloadUnusedAssets, which the
                // game calls on scene transitions. without this the sprite survives the main menu and
                // then turns white once you load into a save.
                hideFlags = HideFlags.HideAndDontSave,
            };

            if (!texture.LoadImage(png))
            {
                Log.Error($"{path} is not a PNG the engine can decode.");
                Object.Destroy(texture);
                return null;
            }

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                PixelsPerUnit);

            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;

            return sprite;
        }

        /// <summary>
        /// Destroy a sprite from <see cref="LoadPng"/> together with its texture.
        /// </summary>
        public static void Destroy(Sprite? sprite)
        {
            if (sprite == null)
            {
                return;
            }

            Texture2D texture = sprite.texture;
            Object.DestroyImmediate(sprite);
            if (texture != null)
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
