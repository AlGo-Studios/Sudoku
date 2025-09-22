#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

public static class SudokuLevelGenerator
{
    [MenuItem("Tools/Sudoku/Generate 300 Levels (Resources)")]
    public static void Generate()
    {
        // Tam deterministik istiyorsan sabit seed ver:
        Random.InitState(20250915);

        var db = new LevelDatabase();
        for (int level = 1; level <= 300; level++)
        {
            var diff = LevelRepository.MapDifficulty(level);       // 1–100 E, 101–200 M, 201–300 D
            int[,] puz = Generator.GeneratePuzzle(diff);
            int[,] sol = Solver.SolveSudoku((int[,])puz.Clone());

            db.levels.Add(new LevelEntry {
                level = level,
                difficulty = (int)diff,
                puzzle = LevelRepository.Flatten(puz),
                solution = LevelRepository.Flatten(sol)
            });

            if (level % 25 == 0)
                EditorUtility.DisplayProgressBar("Generate Levels", $"Level {level}/300", level/300f);
        }
        EditorUtility.ClearProgressBar();

        Directory.CreateDirectory("Assets/Resources");
        File.WriteAllText("Assets/Resources/levels.json", JsonUtility.ToJson(db));
        AssetDatabase.Refresh();
        Debug.Log("Wrote: Assets/Resources/levels.json");
    }
}
#endif
