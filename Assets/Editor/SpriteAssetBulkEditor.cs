using UnityEngine;
using UnityEditor;
using TMPro;
using System.Collections.Generic;

public class SpriteAssetBulkEditor : EditorWindow
{
    [MenuItem("Tools/Bulk Update Sprite Glyphs")]
    public static void ShowWindow()
    {
        GetWindow<SpriteAssetBulkEditor>("Bulk Update Sprite Glyphs");
    }

    private TMP_SpriteAsset asset;
    private float newScale = 1.0f;
    private float newBX = 0.0f;
    private float newBY = 0.0f;

    void OnGUI()
    {
        asset = (TMP_SpriteAsset)EditorGUILayout.ObjectField("Sprite Asset", asset, typeof(TMP_SpriteAsset), false);
        newScale = EditorGUILayout.FloatField("Scale", newScale);
        newBX = EditorGUILayout.FloatField("BX", newBX);
        newBY = EditorGUILayout.FloatField("BY", newBY);

        if (GUILayout.Button("Update All Glyphs"))
        {
            if (asset != null)
            {
                UpdateGlyphs();
            }
        }
    }

    void UpdateGlyphs()
    {
        Undo.RecordObject(asset, "Batch Fix Sprite Glyphs");

        foreach (var character in asset.spriteCharacterTable)
        {
            character.scale = newScale;
        }
        foreach (var glyph in asset.spriteGlyphTable)
        {
            var metrics = glyph.metrics;
            metrics.horizontalBearingX = newBX;
            metrics.horizontalBearingY = newBY;
            glyph.metrics = metrics;
        }

        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Sprite Glyphs updated: " + asset.name);
    }
}
