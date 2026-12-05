using System.IO;
using UnityEditor;
using UnityEngine;

public static class P3MaskGenerator
{
    [MenuItem("Tools/Light Escape/Create P3 Digit 5 Mask")]
    public static void CreateMask()
    {
        const int size = 256;

        var texture = new Texture2D(
            size, size, TextureFormat.RGB24, false, true
        );

        var pixels = new Color32[size * size];

        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32(0, 0, 0, 255);

        FillRect(pixels, size, 64, 204, 128, 20);
        FillRect(pixels, size, 64, 118, 20, 106);
        FillRect(pixels, size, 64, 118, 128, 20);
        FillRect(pixels, size, 172, 32, 20, 106);
        FillRect(pixels, size, 64, 32, 128, 20);

        texture.SetPixels32(pixels);
        texture.Apply();

        const string folder = "Assets/Textures";
        Directory.CreateDirectory(folder);

        string path = AssetDatabase.GenerateUniqueAssetPath(
            folder + "/P3_Digit5_Mask.png"
        );

        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path);

        var importer =
            (TextureImporter)AssetImporter.GetAtPath(path);

        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = true;
        importer.textureCompression =
            TextureImporterCompression.Uncompressed;

        importer.SaveAndReimport();

        Selection.activeObject =
            AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static void FillRect(
        Color32[] pixels, int size,
        int x, int y, int width, int height)
    {
        for (int row = y; row < y + height; row++)
        {
            for (int col = x; col < x + width; col++)
            {
                pixels[row * size + col] =
                    new Color32(255, 255, 255, 255);
            }
        }
    }
}