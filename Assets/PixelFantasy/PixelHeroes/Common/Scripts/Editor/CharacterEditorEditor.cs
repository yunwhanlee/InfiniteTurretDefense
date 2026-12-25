using PixelFantasy.Common.Scripts.EditorScripts;
using UnityEditor;
using UnityEngine;

namespace PixelFantasy.Common.Scripts.Editor
{
    /// <summary>
    /// Adds "Refresh" button to CharacterEditor script.
    /// </summary>
    [CustomEditor(typeof(CharacterEditor))]
    public class CharacterEditorEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            if (GUILayout.Button("Refresh"))
            {
                ((CharacterEditor) target).SpriteCollection.Refresh();
            }
        }
    }
}