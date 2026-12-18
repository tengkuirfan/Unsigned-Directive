using System;
using CustomGameDataLoader;
using UnityEngine;
using UnsignedDirective.Utils;

namespace UnsignedDirective.Badge
{
    internal sealed class OperatorBadge : IDisposable
    {
        private const string ImageId = "OperatorBadgeUnsignedDirective";
        private const string RelativePath = "images/OperatorBadgeUnsignedDirective.png";

        private static readonly ModLogger Log = ModLogger.For("badge");

        private Sprite? _sprite;

        public void Register(CustomGameDataRegistrar.IGameDataHelper helper)
        {
            var path = ModFiles.Find(RelativePath);
            if (path == null)
            {
                Log.Error($"{RelativePath} was not found next to the mod dll.");
                return;
            }

            var sprite = SpriteLoader.LoadPng(path, ImageId);
            if (sprite == null) return;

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
