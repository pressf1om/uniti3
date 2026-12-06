using System;
using UnityEditor;

namespace LastDescent.Editor
{
    public sealed class MountainArtImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.EndsWith("/entity-rigged.fbx",StringComparison.Ordinal)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importAnimation = true;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips) clip.loopTime = true;
            if (clips.Length != 0) importer.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if (assetPath.EndsWith("/terrain-1518-858.png",StringComparison.Ordinal))
            {
                importer.isReadable=true;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.sRGBTexture=false;
                importer.mipmapEnabled=false;
            }
            else if (assetPath.EndsWith("_nor_gl_1k.jpg",StringComparison.Ordinal))
                importer.textureType=TextureImporterType.NormalMap;
        }
    }
}
