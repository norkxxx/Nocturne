using System;

namespace Nocturne
{
    // Geometry is in canvas units, with the origin at the top left of the screen.
    // The part list never changes. Only the visible range moves.
    internal readonly struct PartWindow
    {
        internal const int MaxColumns = 8, MaxRows = 5;
        internal const float Gap = 3, Pad = 6, Rail = 22;
        internal readonly int Count, Columns, Rows, VisibleRows;
        internal readonly float CellWidth, CellHeight, Header, Left, Top;
        internal float StepX => CellWidth + Gap;
        internal float StepY => CellHeight + Gap;
        internal int LastRow => Math.Max(0, Rows - VisibleRows);
        internal float GridWidth => Columns * StepX - Gap;
        internal float GridHeight => VisibleRows * StepY - Gap;
        internal readonly bool HasRail;
        internal float Width => Pad * 2 + GridWidth + (HasRail ? Rail : 0);
        internal float Height => Pad * 2 + Header + GridHeight;
        internal int Clamp(int row) => Math.Max(0, Math.Min(LastRow, row));
        internal int First(int row) => Clamp(row) * Columns;
        internal int End(int row) => Math.Min(Count, First(row) + VisibleRows * Columns);
        internal int FromThumb(float fraction) => Clamp((int)Math.Round(fraction * LastRow));
        internal float Thumb(int row) => LastRow == 0 ? 0 : (float)Clamp(row) / LastRow;
        internal int Reflow(int oldFirst) => Clamp(oldFirst / Columns);

        // Typing must not move the search field, even when there are no matches.
        internal PartWindow(PartWindow original, int matches)
        {
            this = original;
            Count = matches;
            Rows = matches == 0 ? 0 : 1 + (matches - 1) / Columns;
        }

        internal PartWindow(int count, float width, float height, float slotX, float slotY,
                            float cellWidth, float cellHeight, bool hasEmpty)
        {
            if (count < 1 || width < 100 || height < 120 || cellWidth <= 0 || cellHeight <= 0)
                throw new ArgumentOutOfRangeException();
            Count = count;
            float margin = Math.Min(12, width * .02f);
            float top = height * .14f, bottom = height * .11f;
            float space = height - top - bottom - 2 * Pad;
            float availableWidth = width - 2 * margin - 2 * Pad - Rail;
            // Reserve space for the input even on mandatory slots without Empty.
            int extra = hasEmpty && width * .46f - 2 * Pad - Rail < 3 * cellWidth + 2 * Gap ? 2 : 1;
            float scale = Math.Min(1, Math.Min(availableWidth / cellWidth,
                              (space - extra * Gap) / (cellHeight * (extra + 1))));
            CellWidth = cellWidth * scale;
            CellHeight = cellHeight * scale;
            Header = extra * (CellHeight + Gap);
            // Keep space for the weapon on narrow displays, even if eight columns fit.
            float target = Math.Min(availableWidth, Math.Max(CellWidth, width * .46f - 2 * Pad - Rail));
            Columns = Math.Max(1, Math.Min(Math.Min(count, MaxColumns),
                       (int)((target + Gap) / (CellWidth + Gap))));
            Rows = 1 + (count - 1) / Columns;
            VisibleRows = Math.Max(1, Math.Min(Math.Min(Rows, MaxRows),
                          (int)((space - Header + Gap) / (CellHeight + Gap))));
            HasRail = Rows > VisibleRows;
            float offset = CellWidth * .5f + 9;
            float right = slotX + offset;
            float left = slotX - offset - Width;
            float x = right + Width <= width - margin || (left < margin && slotX < width * .5f)
                ? right : left;
            Left = Math.Max(margin, Math.Min(width - margin - Width, x));
            Top = Math.Max(top, Math.Min(height - bottom - Height, slotY - Height * .5f));
        }

        // Preserve fractional trackpad ticks and avoid a large jump on high-resolution mice.
        internal int Wheel(int row, float delta, ref float remainder)
        {
            if (delta == 0 || LastRow == 0) return Clamp(row);
            if ((remainder < 0) != (delta < 0)) remainder = 0;
            remainder += Math.Max(-MaxRows, Math.Min(MaxRows, delta));
            int ticks = (int)remainder;
            remainder -= ticks;
            return Clamp(row - ticks);
        }
    }
}
