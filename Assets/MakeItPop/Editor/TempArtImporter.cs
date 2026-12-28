using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MakeItPop.EditorTools
{
    /// <summary>아트에서 받은 layout.json의 형식. 필요한 항목만 읽는다.</summary>
    [Serializable]
    public class TempArtLayout
    {
        [Serializable]
        public class SpriteInfo
        {
            public string file;
            public float[] size_1080p;
            public float[] anchored_from_center;
            public float[] pivot_normalized;
            public float[] nine_slice_border_px;
        }

        [Serializable]
        public class LabelInfo
        {
            public string key;
            public string anchor;
            public float x;
            public float y;
            public float rotation_deg_clockwise;
            public string sprite;
        }

        [Serializable]
        public class PopupInfo
        {
            public string id;
            public string title_key;
            public float[] rect;
            public string notch_side;
            public float notch_y;
        }

        /// <summary>인터뷰 화면에 놓는 그림 하나. rect는 화면 왼쪽 위 기준의 x, y, 너비, 높이.</summary>
        [Serializable]
        public class Placement
        {
            public string state;
            public string id;
            public string file;
            public float[] rect;
        }

        [Serializable]
        public class Hotspot
        {
            public string id;
            public float[] rect;
        }

        [Serializable]
        public class TextArea
        {
            public float[] rect;
            public int size;
        }

        [Serializable]
        public class TextAreas
        {
            public TextArea dialog, name_left, name_right, title, clue_count, clue_found;
        }

        [Serializable]
        public class InterviewInfo
        {
            public List<Placement> placements;
            public List<Hotspot> hotspots;
            public TextAreas text_areas;
        }

        public InterviewInfo interview;
        public List<SpriteInfo> sprites;
        public List<LabelInfo> labels;
        public List<PopupInfo> popups;

        public static TempArtLayout Load() =>
            JsonUtility.FromJson<TempArtLayout>(File.ReadAllText(TempArtImporter.Folder + "layout.json"));

        public SpriteInfo Sprite(string file) => sprites.Find(s => s.file == file + ".png");
    }

    /// <summary>
    /// TempArt 폴더의 그림에 임포트 설정을 자동으로 적용한다.
    /// 같은 이름의 새 그림으로 바꿔도 설정이 그대로 유지된다.
    /// </summary>
    public class TempArtImporter : AssetPostprocessor
    {
        public const string Folder = PrototypeBuilder.Root + "/TempArt/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            string file = assetPath.Substring(Folder.Length);

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 200;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = file.StartsWith("desk/") ? 4096 : 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; // 늘리거나 반복해서 쓰는 그림이 있다
            importer.SetTextureSettings(settings);

            TempArtLayout.SpriteInfo info = TempArtLayout.Load().sprites.Find(s => s.file == file);
            float[] b = info?.nine_slice_border_px; // 왼쪽, 아래, 오른쪽, 위
            if (b != null && b.Length == 4) importer.spriteBorder = new Vector4(b[0], b[1], b[2], b[3]);
        }
    }
}
