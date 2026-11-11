using System;
using CustomGameDataLoader;
using UnityEngine;
using UnsignedDirective.Utils;

namespace UnsignedDirective.Badge
{
    /// <summary>
    /// The operator badge card this scenario awards, shown on the scenario selection screen and
    /// next to the operator level.
    /// </summary>
    /// <remarks>
    /// scenarios/unsigned-directive.json points at it by id:
    /// <code>
    /// "PlayerBadge": {
    ///   "Title":   "@player-badge.unsigned-directive.title",
    ///   "ImageId": "OperatorBadgeUnsignedDirective"
    /// }
    /// </code>
    /// PlayerBadge.ImageId resolves against GameData's <b>Images</b> dictionary (vanilla Hexagonal hard
    /// uses "OperatorBadgeClassicHard", which lives there), so the sprite goes in with AddOrReplaceImage.
    /// Icons are a different dictionary; putting the badge there would leave PlayerBadge blank.
    /// <para>
    /// A missing or corrupt PNG only costs the badge image, never the whole mod load.
    /// </para>
    /// </remarks>
    internal sealed class OperatorBadge : IDisposable
    {
        /// <summary>What PlayerBadge.ImageId in the scenario json has to say.</summary>
        public const string ImageId = "OperatorBadgeUnsignedDirective";

        /// <summary>Location of the artwork inside the mod folder. The csproj copies images\*.png there.</summary>
        private const string RelativePath = "images/OperatorBadgeUnsignedDirective.png";

        private static readonly ModLogger Log = ModLogger.For("badge");

        private Sprite? _sprite;

        public void Register(CustomGameDataRegistrar.IGameDataHelper helper)
        {
            string? path = ModFiles.Find(RelativePath);
            if (path == null)
            {
                Log.Error($"{RelativePath} was not found next to the mod dll. Check that the build copied the images folder into the mod output.");
                return;
            }

            Sprite? sprite = SpriteLoader.LoadPng(path, ImageId);
            if (sprite == null)
            {
                return;
            }

            helper.AddOrReplaceImage(ImageId, sprite);
            _sprite = sprite;

            Log.Info($"Registered image '{ImageId}' ({sprite.texture.width}x{sprite.texture.height}) from {path}");
        }

        public void Dispose()
        {
            SpriteLoader.Destroy(_sprite);
            _sprite = null;
        }
    }
}
