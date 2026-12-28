using MMF.Run;
using UnityEditor;
using UnityEngine;

namespace MMF.Editor
{
    internal static class RecipeBookMenu
    {
        [MenuItem("MMF/清空菜谱本")]
        private static void Clear()
        {
            if (!EditorUtility.DisplayDialog("清空菜谱本", "确定清空所有已发现的菜谱和种族喜好记录吗？", "清空", "取消"))
                return;

            var book = Application.isPlaying ? Object.FindAnyObjectByType<RecipeBook>() : null;
            if (book != null) book.Clear();
            else new RecipeSave().Save(RecipeSave.DefaultPath);
        }
    }
}
