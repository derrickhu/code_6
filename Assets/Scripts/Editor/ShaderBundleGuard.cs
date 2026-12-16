using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlueDiver.EditorTools
{
    /// <summary>
    /// 保障微信 WebGL / Mac 构建永不裁剪自定义波涛海面与动态探照灯 Shader（防真机粉块！）。
    /// 自动将 Shader 写入 GraphicsSettings.m_AlwaysIncludedShaders，并生成 Resources/Materials 材质资产。
    /// </summary>
    [InitializeOnLoad]
    public sealed class ShaderBundleGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder => -100;

        static readonly (string shaderName, string matPath)[] RequiredShaders =
        {
            ("BlueDiver/LivingOcean", "Assets/Resources/Materials/Mat_LivingOcean.mat"),
            ("BlueDiver/DynamicLighting", "Assets/Resources/Materials/Mat_DynamicLighting.mat"),
        };

        static ShaderBundleGuard()
        {
            EditorApplication.delayCall += EnsureAll;
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            EnsureAll();
        }

        public static void EnsureAll()
        {
            bool changed = false;
            var graphicsObj = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            SerializedObject so = graphicsObj != null ? new SerializedObject(graphicsObj) : null;
            SerializedProperty listProp = so?.FindProperty("m_AlwaysIncludedShaders");

            Directory.CreateDirectory("Assets/Resources/Materials");

            foreach (var (shaderName, matPath) in RequiredShaders)
            {
                var sh = Shader.Find(shaderName);
                if (sh == null)
                {
                    Debug.LogWarning($"[ShaderBundleGuard] Shader not found: {shaderName}");
                    continue;
                }

                // 1. 写入 AlwaysIncludedShaders
                if (listProp != null)
                {
                    bool exists = false;
                    for (int i = 0; i < listProp.arraySize; i++)
                    {
                        if (listProp.GetArrayElementAtIndex(i).objectReferenceValue == sh)
                        {
                            exists = true;
                            break;
                        }
                    }
                    if (!exists)
                    {
                        int idx = listProp.arraySize;
                        listProp.InsertArrayElementAtIndex(idx);
                        listProp.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                        changed = true;
                    }
                }

                // 2. 同步 Resources/Materials/*.mat（让 Unity 打包管线按 Resources 强引用打包！）
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(sh);
                    AssetDatabase.CreateAsset(mat, matPath);
                    changed = true;
                }
                else if (mat.shader != sh)
                {
                    mat.shader = sh;
                    EditorUtility.SetDirty(mat);
                    changed = true;
                }
            }

            if (changed)
            {
                so?.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[ShaderBundleGuard] Synced AlwaysIncludedShaders + Resources/Materials/*.mat");
            }
        }
    }
}
