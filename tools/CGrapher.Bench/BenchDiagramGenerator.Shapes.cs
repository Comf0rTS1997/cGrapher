using System.Globalization;

namespace CGrapher.Bench;

internal sealed partial class BenchDiagramGenerator
{
    private const int MinNodeWidth = 100;
    private const int MaxNodeWidth = 170;
    private const int MinNodeHeight = 50;
    private const int MaxNodeHeight = 90;
    private const int SizeStep = 10;
    private const double Jitter = 10;

    // A few shapes are pushed half a slot over, so some straddle section edges and get clipped.
    private const double StraddleRatio = .01;
    private const double StraddleShift = .5;
    private const double ImageRatio = .02;
    private const double FillImageRatio = .3;
    private const double CustomColorRatio = .1;
    private const double TextColorRatio = .05;
    private const double BoldRatio = .1;
    private const double ItalicRatio = .05;
    private const double UnderlineRatio = .03;
    private const int ImageCount = 6;
    private const int ImageSize = 48;
    private const int RgbChannelLimit = 256;

    // Weights per kind; text nodes are common in real diagrams, as are rounded boxes.
    private static readonly (string Kind, int Weight)[] shapeKinds =
    [
        ("rectangle", 20), ("roundedRectangle", 25), ("ellipse", 10), ("diamond", 8),
        ("hexagon", 7), ("parallelogram", 7), ("cylinder", 8), ("text", 15),
    ];

    private static readonly string[] paletteNames = ["blue", "teal", "green", "yellow", "orange", "red", "purple", "gray"];

    private static readonly string[] words =
    [
        "Order", "service", "queue", "cache", "Validate", "payment", "user", "session", "token", "Load", "config",
        "worker", "pool", "Retry", "policy", "audit", "log", "Ship", "invoice", "report", "API", "gateway", "auth",
        "Index", "search", "shard", "replica", "Backup", "restore", "metrics", "alert", "Deploy", "build", "release",
        "storage", "blob", "Notify", "email", "webhook", "Parse", "input", "schema", "transform", "Merge", "result",
        "customer", "profile", "Checkout", "cart", "inventory", "stock", "Route", "dispatch", "scheduler", "job",
    ];

    // Share of labels by word count: empty, short, medium and long enough to wrap.
    private static readonly (int MinWords, int MaxWords, int Weight)[] labelLengths = [(0, 0, 8), (1, 2, 50), (3, 5, 35), (6, 12, 7)];

    private void AddImages()
    {
        for (var i = 0; i < ImageCount; i++)
        {
            var id = string.Create(CultureInfo.InvariantCulture, $"i{i + 1}");
            var data = BenchPng.Stripes(ImageSize, i, RandomRgb(), RandomRgb());
            images.Add(new BenchImage(id, data));
        }
    }

    // Rows continue past the planned grid when empty slots leave too few shapes, so the node count is always exact.
    private void AddShapes()
    {
        var shapeCount = spec.NodeCount - sections.Count;
        for (var row = 0; shapes.Count < shapeCount; row++)
        {
            for (var column = 0; column < columns && shapes.Count < shapeCount; column++)
            {
                if (random.NextDouble() < EmptySlotRatio)
                {
                    continue;
                }

                var shape = ShapeNode(column, row);
                shapes.Add(shape);
                shapeBySlot[SlotKey(column, row)] = shape;
            }
        }

        rows = Math.Max(rows, (int)Math.Ceiling(shapes.Max(shape => shape.Y) / SlotHeight));
    }

    private BenchNode ShapeNode(int column, int row)
    {
        var width = Stepped(MinNodeWidth, MaxNodeWidth);
        var height = Stepped(MinNodeHeight, MaxNodeHeight);
        var straddle = random.NextDouble() < StraddleRatio ? StraddleShift : 0;
        var x = ((column + straddle) * SlotWidth) + ((SlotWidth - width) / 2) + Signed(Jitter);
        var y = ((row + straddle) * SlotHeight) + ((SlotHeight - height) / 2) + Signed(Jitter);
        var image = random.NextDouble() < ImageRatio ? images[random.Next(images.Count)].Id : null;
        return new BenchNode
        {
            Id = NextNodeId(),
            Kind = Weighted(shapeKinds),
            X = Math.Round(x),
            Y = Math.Round(y),
            Width = width,
            Height = height,
            Label = Label(),
            Color = random.NextDouble() < CustomColorRatio ? CustomColor() : PaletteColor(),
            Bold = random.NextDouble() < BoldRatio,
            Italic = random.NextDouble() < ItalicRatio,
            Underline = random.NextDouble() < UnderlineRatio,
            TextColor = random.NextDouble() < TextColorRatio ? PaletteColor() : null,
            ImageId = image,
            ImageMode = image is not null && random.NextDouble() < FillImageRatio ? "fill" : "icon",
        };
    }

    private string Label()
    {
        var total = labelLengths.Sum(length => length.Weight);
        var pick = random.Next(total);
        foreach (var (minWords, maxWords, weight) in labelLengths)
        {
            if (pick < weight)
            {
                return Words(minWords, maxWords);
            }

            pick -= weight;
        }

        return string.Empty;
    }

    private string Words(int minWords, int maxWords)
    {
        var count = random.Next(minWords, maxWords + 1);
        return string.Join(' ', Enumerable.Range(0, count).Select(_ => words[random.Next(words.Length)]));
    }

    private string PaletteColor() => paletteNames[random.Next(paletteNames.Length)];

    private string CustomColor()
    {
        var (r, g, b) = RandomRgb();
        return string.Create(CultureInfo.InvariantCulture, $"#{r:x2}{g:x2}{b:x2}");
    }

    private (byte R, byte G, byte B) RandomRgb() =>
        ((byte)random.Next(RgbChannelLimit), (byte)random.Next(RgbChannelLimit), (byte)random.Next(RgbChannelLimit));

    private string Weighted((string Value, int Weight)[] choices)
    {
        var pick = random.Next(choices.Sum(choice => choice.Weight));
        foreach (var (value, weight) in choices)
        {
            if (pick < weight)
            {
                return value;
            }

            pick -= weight;
        }

        return choices[^1].Value;
    }

    private int Stepped(int min, int max) => min + (random.Next(((max - min) / SizeStep) + 1) * SizeStep);

    private double Signed(double magnitude) => ((random.NextDouble() * 2) - 1) * magnitude;
}
