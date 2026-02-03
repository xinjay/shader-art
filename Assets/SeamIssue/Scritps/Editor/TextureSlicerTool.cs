using UnityEngine;
using UnityEditor;
using System.IO;

public class TextureSlicerTool : EditorWindow
{
    private Texture2D sourceTexture;
    private Shader maskShader;
    private int cellWidth = 512;
    private int cellHeight = 512;

    // 掩码定义 (位运算)
    // 0001: 左, 0010: 右, 0100: 上, 1000: 下
    private const int MASK_LEFT = 1;
    private const int MASK_RIGHT = 2;
    private const int MASK_UP = 4;
    private const int MASK_DOWN = 8;

    [MenuItem("Tools/Texture Slicer")]
    public static void ShowWindow()
    {
        GetWindow<TextureSlicerTool>("Texture Slicer");
    }

    private void OnGUI()
    {
        GUILayout.Label("贴图智能切分工具", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        sourceTexture = (Texture2D)EditorGUILayout.ObjectField("源贴图 (Source)", sourceTexture, typeof(Texture2D), false);
        maskShader = (Shader)EditorGUILayout.ObjectField("使用的Shader", maskShader, typeof(Shader), false);
        cellWidth = EditorGUILayout.IntField("切片宽度 (Width)", cellWidth);
        cellHeight = EditorGUILayout.IntField("切片高度 (Height)", cellHeight);
        EditorGUILayout.Space();
        if (GUILayout.Button("开始切分 (Slice Texture)"))
        {
            if (sourceTexture == null)
            {
                EditorUtility.DisplayDialog("错误", "请先选择一张贴图！", "OK");
                return;
            }

            SliceTexture();
        }

        EditorGUILayout.HelpBox(
            "说明：\n" +
            "1. 工具会自动根据邻接情况向外扩展1像素。\n" +
            "2. 输出文件将包含掩码信息，格式: name_r_c_mask.png\n" +
            "3. 掩码: 1=左, 2=右, 4=上, 8=下 (累加值)",
            MessageType.Info);
    }

    private void SliceTexture()
    {
        var path = AssetDatabase.GetAssetPath(sourceTexture);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        bool isReadable = importer.isReadable;
        TextureImporterCompression compression = importer.textureCompression;

        if (!isReadable || compression != TextureImporterCompression.Uncompressed)
        {
            importer.isReadable = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        ProcessSlicing(path);

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("完成", "贴图切分完成！", "OK");
    }

    private void ProcessSlicing(string assetPath)
    {
        var texWidth = sourceTexture.width;
        var texHeight = sourceTexture.height;
        var cols = texWidth / cellWidth;
        var rows = texHeight / cellHeight;
        var dir = Path.GetDirectoryName(assetPath);
        var fileName = Path.GetFileNameWithoutExtension(assetPath);
        var outputFolder = Path.Combine(dir, fileName + "_Slices");
        var outputFolder_mat = Path.Combine(dir, fileName + "_Slices_mat");

        if (!Directory.Exists(outputFolder))
        {
            Directory.CreateDirectory(outputFolder);
            AssetDatabase.ImportAsset(outputFolder);
        }
        if (!Directory.Exists(outputFolder_mat))
        {
            Directory.CreateDirectory(outputFolder_mat);
            AssetDatabase.ImportAsset(outputFolder_mat);
        }
        for (var r = 0; r < rows; r++)
        {
            for (var c = 0; c < cols; c++)
            {
                var mask = 0;
                var hasLeft = c > 0;
                var hasRight = c < cols - 1;
                var hasDown = r > 0;
                var hasUp = r < rows - 1;


                if (hasLeft) mask |= MASK_LEFT;
                if (hasRight) mask |= MASK_RIGHT;
                if (hasUp) mask |= MASK_UP;
                if (hasDown) mask |= MASK_DOWN;

                var baseX = c * cellWidth;
                var baseY = r * cellHeight;

                var readX = baseX;
                var readY = baseY;
                var readW = cellWidth;
                var readH = cellHeight;

                if (hasLeft)
                {
                    readX -= 1;
                    readW += 1;
                }

                if (hasRight)
                {
                    readW += 1;
                }

                if (hasDown)
                {
                    readY -= 1;
                    readH += 1;
                }

                if (hasUp)
                {
                    readH += 1;
                }

                var pixels = sourceTexture.GetPixels(readX, readY, readW, readH);
                var newTex = new Texture2D(readW, readH);
                newTex.SetPixels(pixels);
                newTex.Apply();
                var bytes = newTex.EncodeToPNG();
                var outFilename = $"{fileName}_{r}_{c}_mask{mask}.png";
                var outPath = Path.Combine(outputFolder, outFilename);
                File.WriteAllBytes(outPath, bytes);
                AssetDatabase.ImportAsset(outPath);

                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
                var outputMatName = $"{fileName}_{r}_{c}_mask{mask}.mat";
                var outputMatPath = Path.Combine(outputFolder_mat, outputMatName);
                var mat = new Material(maskShader);
                mat.mainTexture = tex;
                mat.SetInt("_NeighborMask", mask);
                AssetDatabase.CreateAsset(mat, outputMatPath);
            }
        }
    }
}