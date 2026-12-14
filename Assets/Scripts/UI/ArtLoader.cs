using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 그림 로더. 먼저 Sprite 에셋을 찾고, 없으면 같은 경로의
    /// "{이름}.img.b64" 텍스트(Base64 인코딩된 PNG)를 디코딩합니다.
    /// 바이너리 파일을 올릴 수 없는 환경에서도 그림을 저장소에 포함하기 위한 방식입니다.
    /// </summary>
    public static class ArtLoader
    {
        private static readonly Dictionary<string, Sprite> Cache =
            new Dictionary<string, Sprite>();

        public static Sprite LoadSprite(string resourcesPath)
        {
            Sprite cached;
            if (Cache.TryGetValue(resourcesPath, out cached)) return cached;
            Sprite sprite = Resources.Load<Sprite>(resourcesPath);
            if (sprite == null)
            {
                TextAsset text = Resources.Load<TextAsset>(resourcesPath + ".img.b64");
                if (text != null && !string.IsNullOrEmpty(text.text))
                {
                    try
                    {
                        byte[] bytes = Convert.FromBase64String(text.text.Replace("\n", "").Replace("\r", "").Trim());
                        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        if (tex.LoadImage(bytes))
                        {
                            sprite = Sprite.Create(tex,
                                new Rect(0, 0, tex.width, tex.height),
                                new Vector2(0.5f, 0.5f), 100f);
                        }
                    }
                    catch (FormatException)
                    {
                        sprite = null;
                    }
                }
            }
            Cache[resourcesPath] = sprite;
            return sprite;
        }
    }
}
