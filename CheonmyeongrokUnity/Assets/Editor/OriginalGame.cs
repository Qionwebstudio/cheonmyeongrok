using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Cheonmyeongrok.Editor
{
    static class OriginalGame
    {
        [MenuItem("Cheonmyeongrok/Open Original Practice")]
        static void OpenPractice() => Open("practice.html", "play");

        [MenuItem("Cheonmyeongrok/Open Original Reference")]
        static void OpenReference() => Open("index.html", "");

        static void Open(string page, string fragment)
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "OriginalWeb", page));
            if (!File.Exists(path))
            {
                EditorUtility.DisplayDialog("Cheonmyeongrok", "OriginalWeb is missing from the project folder.", "OK");
                return;
            }
            var address = new UriBuilder(Uri.UriSchemeFile, "") { Path = path, Fragment = fragment };
            Application.OpenURL(address.Uri.AbsoluteUri);
        }
    }
}
