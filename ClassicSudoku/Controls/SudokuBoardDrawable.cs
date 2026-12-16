using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;
using System.Collections;

namespace ClassicSudoku.Controls;

public class SudokuBoardDrawable : IDrawable
{
    private IEnumerable? _cells;
    private SudokuCell[]? _cellArray;

    public void UpdateCells(IEnumerable? cells)
    {
        _cells = cells;
        _cellArray = cells?.Cast<SudokuCell>().ToArray();
    }

    private static ThemePalette GetPalette()
    {
        var resources = Application.Current!.Resources;
        return new ThemePalette(
            ThinColor: (Color)resources["GridInner"],
            ThickColor: (Color)resources["GridBold"],
            SelectedBg: (Color)resources["CellSelected"],
            ErrorBg: (Color)resources["CellErrorBg"],
            SameNumberBg: (Color)resources["CellSameNum"],
            HighlightBg: (Color)resources["CellHighlight"],
            GivenBg: (Color)resources["CellGiven"],
            DefaultBg: (Color)resources["CellUser"],
            GivenNumberColor: (Color)resources["GivenFg"],
            ErrorNumberColor: (Color)resources["MistakeColor"],
            UserNumberColor: (Color)resources["UserFg"],
            NoteNumberColor: (Color)resources["PencilFg"],
            ErrorPulseColor: (Color)resources["ErrorFlash"]);
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var palette = GetPalette();

        var width = dirtyRect.Width;
        var height = dirtyRect.Height;
        var cellSize = width / 9;

        if (_cellArray != null)
        {
            for (int i = 0; i < _cellArray.Length; i++)
            {
                var cell = _cellArray[i];
                if (cell == null) continue;

                var row = i / 9;
                var col = i % 9;
                var x = col * cellSize;
                var y = row * cellSize;

                // Draw Background
                canvas.FillColor = GetBackgroundColor(cell, palette);
                canvas.FillRectangle(x, y, cellSize, cellSize);

                // Draw Value
                if (cell.Value > 0)
                {
                    canvas.FontColor = GetNumberColor(cell, palette);
                    canvas.FontSize = 22;
                    // Center text
                    canvas.DrawString(cell.Value.ToString(), x, y, cellSize, cellSize, HorizontalAlignment.Center, VerticalAlignment.Center);
                }
                else if (cell.HasNotes)
                {
                    canvas.FontColor = palette.NoteNumberColor;
                    canvas.FontSize = 9;
                    
                    // Draw notes 3x3 grid inside cell
                    float noteCellSize = cellSize / 3;
                    for (int n = 1; n <= 9; n++)
                    {
                        if (cell.Notes.Contains(n))
                        {
                            int nRow = (n - 1) / 3;
                            int nCol = (n - 1) % 3;
                            float nx = x + nCol * noteCellSize;
                            float ny = y + nRow * noteCellSize;
                            canvas.DrawString(n.ToString(), nx, ny, noteCellSize, noteCellSize, HorizontalAlignment.Center, VerticalAlignment.Center);
                        }
                    }
                }

                if (cell.IsErrorPulse)
                {
                    canvas.StrokeColor = palette.ErrorPulseColor;
                    canvas.StrokeSize = Math.Max(3f, cellSize * 0.075f);
                    var inset = Math.Max(2f, cellSize * 0.08f);
                    canvas.DrawRectangle(x + inset, y + inset, cellSize - (inset * 2), cellSize - (inset * 2));
                }
            }
        }

        // Draw Lines
        canvas.StrokeColor = palette.ThinColor;
        canvas.StrokeSize = 1;

        for (int i = 1; i < 9; i++)
        {
            if (i % 3 == 0) continue;
            float pos = i * cellSize;
            canvas.DrawLine(pos, 0, pos, height);
            canvas.DrawLine(0, pos, width, pos);
        }

        canvas.StrokeColor = palette.ThickColor;
        canvas.StrokeSize = 1.5f;

        for (int i = 3; i < 9; i += 3)
        {
            float pos = i * cellSize;
            canvas.DrawLine(pos, 0, pos, height);
            canvas.DrawLine(0, pos, width, pos);
        }

        // Draw an explicit outer frame so board border color is clearly visible.
        canvas.StrokeColor = palette.ThickColor;
        canvas.StrokeSize = 1.5f;
        canvas.DrawRectangle(1, 1, Math.Max(0, width - 2), Math.Max(0, height - 2));
    }

    private static Color GetBackgroundColor(SudokuCell cell, ThemePalette palette)
    {
        if (cell.State == CellState.Error)
        {
            return palette.ErrorBg;
        }

        return cell switch
        {
            _ when cell.IsSelected => palette.SelectedBg,
            _ when cell.State == CellState.SameNumber => palette.SameNumberBg,
            _ when cell.State == CellState.Highlighted => palette.HighlightBg,
            _ when cell.Value > 0 => palette.GivenBg,
            _ when cell.IsGiven => palette.GivenBg,
            _ => palette.DefaultBg
        };
    }

    private static Color GetNumberColor(SudokuCell cell, ThemePalette palette)
    {
        if (cell.IsGiven) return palette.GivenNumberColor;

        return cell.State == CellState.Error
            ? palette.ErrorNumberColor
            : palette.UserNumberColor;
    }

    private sealed record ThemePalette(
        Color ThinColor,
        Color ThickColor,
        Color SelectedBg,
        Color ErrorBg,
        Color SameNumberBg,
        Color HighlightBg,
        Color GivenBg,
        Color DefaultBg,
        Color GivenNumberColor,
        Color ErrorNumberColor,
        Color UserNumberColor,
        Color NoteNumberColor,
        Color ErrorPulseColor);
}
