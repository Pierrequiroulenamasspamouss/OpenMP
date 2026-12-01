using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Kampai.Util.AssetEditor
{
    public static class FixTexturesTool
    {
        [MenuItem("Kampai/fix_textures")]
        public static void FixTextures()
        {
            string assetsPath = Application.dataPath;
            string[] metaFiles = Directory.GetFiles(assetsPath, "*.meta", SearchOption.AllDirectories);

            int fixedCount = 0;
            try
            {
                AssetDatabase.StartAssetEditing();
                for (int i = 0; i < metaFiles.Length; i++)
                {
                    string metaPath = metaFiles[i];
                    if (!metaPath.EndsWith(".png.meta", System.StringComparison.OrdinalIgnoreCase) &&
                        !metaPath.EndsWith(".jpg.meta", System.StringComparison.OrdinalIgnoreCase) &&
                        !metaPath.EndsWith(".tga.meta", System.StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string text = File.ReadAllText(metaPath);
                    if (!text.Contains("TextureImporter:") || !text.Contains("wrapU:"))
                    {
                        continue;
                    }

                    if (fixedCount % 50 == 0)
                    {
                        EditorUtility.DisplayProgressBar("fix_textures", "Fixing Unity 6 texture metadata for Unity 5...", (float)i / metaFiles.Length);
                    }

                    string assetFullPath = metaPath.Substring(0, metaPath.Length - 5).Replace('\\', '/');
                    int assetsIdx = assetFullPath.IndexOf("/Assets/");
                    if (assetsIdx < 0)
                    {
                        continue;
                    }
                    string assetRelPath = assetFullPath.Substring(assetsIdx + 1);

                    TextureImporter importer = AssetImporter.GetAtPath(assetRelPath) as TextureImporter;
                    if (importer == null)
                    {
                        continue;
                    }

                    int wrapU = ParseInt(text, @"wrapU:\s*(\d+)", 0);
                    int filterMode = ParseInt(text, @"filterMode:\s*(\d+)", 1);
                    int aniso = ParseInt(text, @"aniso:\s*(\d+)", 1);
                    int maxSize = ParseInt(text, @"maxTextureSize:\s*(\d+)", 2048);
                    int alphaIsTrans = ParseInt(text, @"alphaIsTransparency:\s*(\d+)", 1);
                    int texType = ParseInt(text, @"textureType:\s*(\d+)", 0);

                    importer.wrapMode = (wrapU == 1) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                    importer.filterMode = (FilterMode)filterMode;
                    importer.anisoLevel = aniso;
                    importer.maxTextureSize = maxSize;
                    importer.alphaIsTransparency = (alphaIsTrans != 0);
                    if (texType == 8)
                    {
                        importer.textureType = TextureImporterType.Sprite;
                    }
                    else
                    {
#if UNITY_5_5_OR_NEWER
                        importer.textureType = TextureImporterType.Default;
#else
                        importer.textureType = TextureImporterType.Image;
#endif
                    }

                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                    fixedCount++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
                AssetDatabase.Refresh();
            }

            Debug.Log(string.Format("[fix_textures] Fixed {0} texture(s) to Unity 5-compatible metadata.", fixedCount));
            EditorUtility.DisplayDialog("fix_textures", string.Format("Fixed {0} texture(s) for Unity 5.", fixedCount), "OK");
        }

        private static int ParseInt(string text, string pattern, int defaultValue)
        {
            Match m = Regex.Match(text, pattern);
            int val;
            if (m.Success && int.TryParse(m.Groups[1].Value, out val))
            {
                return val;
            }
            return defaultValue;
        }
    }
}
