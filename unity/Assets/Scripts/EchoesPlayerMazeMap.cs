using UnityEngine;

namespace Echoes
{
    public sealed partial class EchoesPlayer
    {
        private bool mazeMapOpen, mazeMapRoute;
        private ForestMaze previewedMaze;
        private float mazePreviewRemaining;

        private void UpdateMazeMap(bool keyboard)
        {
            if (!paused) journey.AdvanceMazeFloorClock(Time.unscaledDeltaTime);
            if (!journey.ForestMazeActive)
            {
                mazeMapOpen = mazeMapRoute = false;
                previewedMaze = null;
                mazePreviewRemaining = 0;
                return;
            }
            if (journey.ForestMazeWalkArea && previewedMaze != journey.ForestMaze)
            {
                previewedMaze = journey.ForestMaze;
                mazePreviewRemaining = 10;
            }
            else if (!paused) mazePreviewRemaining = Mathf.Max(0, mazePreviewRemaining - Time.unscaledDeltaTime);
            if (keyboard && !characterOnly && Input.GetKeyDown(KeyCode.F2))
                ToggleMazeMapSettings();
        }

        private void DrawMazePreview()
        {
            var command = view.DrawMazePreview(journey, mazeMapRoute, mazePreviewRemaining);
            if (command == MazeMapCommand.ClosePreview) mazePreviewRemaining = 0;
            if (command == MazeMapCommand.Route) mazeMapRoute = !mazeMapRoute;
        }

        private void ToggleMazeMapSettings()
        {
#if UNITY_EDITOR
            mazeMapOpen = !mazeMapOpen || !editorOperatorVisible;
            if (mazeMapOpen) OperatorWindowRequested?.Invoke();
#else
            mazeMapOpen = !mazeMapOpen || !settings;
            settings = true;
#endif
        }

        private void DrawMazeSettings(GUIStyle button)
        {
            if (LocaleGui.Button(new Rect(291, 12, 158, 31), "返回游戏设置", button)) mazeMapOpen = false;
            else if (view.DrawMazeMapSettings(journey, mazeMapRoute)) mazeMapRoute = !mazeMapRoute;
        }
    }
}
