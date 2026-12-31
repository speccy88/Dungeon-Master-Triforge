using System.Text.Json;
using System.Text.Json.Serialization;
using static ValboisDungeon.Core.Grid;

namespace ValboisDungeon.Core;

// Triforge persists all areas of a slot in one JSON file. Writing 4096 verbose
// objects for each area would stall the game at each autosave. Use the map
// alphabet for plain cells and store every exceptional cell in full. Record
// equality includes new fields so future non-default state goes into Details.
public sealed class SavedTerrain : JsonConverter<Cell[]>
{
    sealed record Layout(string[] Rows, Dictionary<int, Cell> Details);
    static readonly Dictionary<Cell, char> Symbols = "~#^=O123+_$.".ToDictionary(Cell.FromMap, c => c);

    public override Cell[] Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        // The original mod wrote a flat array. On a first load Mine also
        // relocates its tile references if the board was only 32 squares wide.
        if (reader.TokenType == JsonTokenType.StartArray)
            return JsonSerializer.Deserialize<Cell[]>(ref reader, options);
        var grid = JsonSerializer.Deserialize<Layout>(ref reader, options);
        if (grid?.Rows is not { Length: N } || grid.Details == null || grid.Rows.Any(row => row?.Length != N))
            throw new JsonException("Unexpected terrain size");
        var cells = new Cell[Size];
        for (int p = 0; p < Size; p++)
        {
            char symbol = grid.Rows[Y(p)][X(p)];
            if (symbol == '*')
            {
                if (!grid.Details.Remove(p, out var cell) || cell == null)
                    throw new JsonException("Missing terrain details");
                cells[p] = cell;
            }
            else
                cells[p] = Cell.FromMap(symbol);
        }
        if (grid.Details.Count != 0)
            throw new JsonException("Unexpected terrain details");
        return cells;
    }

    public override void Write(Utf8JsonWriter writer, Cell[] cells, JsonSerializerOptions options)
    {
        if (cells.Length == Mine.LegacySide * Mine.LegacySide)
        {
            JsonSerializer.Serialize(writer, cells, options);
            return;
        }
        if (cells.Length != Size)
            throw new JsonException("Unexpected terrain size");
        string[] rows = new string[N];
        Dictionary<int, Cell> details = [];
        Span<char> row = stackalloc char[N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                int p = At(x, y);
                if (!Symbols.TryGetValue(cells[p], out char code))
                {
                    code = '*';
                    details.Add(p, cells[p]);
                }
                row[x] = code;
            }
            rows[y] = new string(row);
        }
        JsonSerializer.Serialize(writer, new Layout(rows, details), options);
    }
}
