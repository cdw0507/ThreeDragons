using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ThreeDragons.EditorTools
{
    /// <summary>
    /// 빌드 직전에 Assets/Data/*.json을 Assets/StreamingAssets/Data/로 복사합니다.
    /// 저장소에는 원본(Assets/Data)만 두고, StreamingAssets 복사본은 .gitignore로 제외합니다.
    /// </summary>
    public class DataBuildPreprocessor : IPreprocessBuildWithReport
    {
        public int callbackOrder { get { return 0; } }

        public void OnPreprocessBuild(BuildReport report)
        {
            string srcDir = Path.Combine(Application.dataPath, "Data");
            string dstDir = Path.Combine(Application.dataPath, "StreamingAssets", "Data");
            Directory.CreateDirectory(dstDir);

            foreach (string fileName in new[] { "officers.json", "cities.json", "scenarios.json", "skills.json", "events.json" })
            {
                string src = Path.Combine(srcDir, fileName);
                string dst = Path.Combine(dstDir, fileName);
                if (!File.Exists(src))
                {
                    Debug.LogError("[ThreeDragons] 데이터 파일이 없습니다: " + src);
                    continue;
                }
                File.Copy(src, dst, true);
                Debug.Log("[ThreeDragons] 빌드용 데이터 복사: " + fileName);
            }
            AssetDatabase.Refresh();
        }
    }
}
