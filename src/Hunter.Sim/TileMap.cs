namespace Hunter.Sim;

public enum Tile : byte { Empty, Solid, OneWay }

public sealed class TileMap
{
    readonly Tile[] _tiles;
    public int Width { get; }
    public int Height { get; }

    public TileMap(int width, int height)
    {
        Width = width; Height = height;
        _tiles = new Tile[width * height];
    }

    public Tile this[int col, int row]
    {
        get
        {
            if (row >= Height) return Tile.Empty;                 // open pit below
            if (col < 0 || col >= Width || row < 0) return Tile.Solid; // walls and ceiling
            return _tiles[row * Width + col];
        }
        set => _tiles[row * Width + col] = value;
    }

    /// <summary>'#' solid, '=' one-way, '@' spawn (feet at bottom of tile), anything else empty.</summary>
    public static TileMap Parse(string[] rows, out (float X, float Y) spawn)
    {
        var map = new TileMap(rows.Max(r => r.Length), rows.Length);
        spawn = (Tuning.TileSize / 2f, 0);
        for (var r = 0; r < rows.Length; r++)
            for (var c = 0; c < rows[r].Length; c++)
            {
                switch (rows[r][c])
                {
                    case '#': map[c, r] = Tile.Solid; break;
                    case '=': map[c, r] = Tile.OneWay; break;
                    case '@': spawn = ((c + 0.5f) * Tuning.TileSize, (r + 1) * Tuning.TileSize); break;
                }
            }
        return map;
    }
}
