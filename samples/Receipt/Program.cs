using System.Globalization;
using TextPress;

string path = args.Length > 0
    ? args[0]
    : Path.Combine(AppContext.BaseDirectory, "Templates", "Receipt.txt");

string model = (await File.ReadAllTextAsync(path)).ReplaceLineEndings();

var items = new[]
{
    new LineItem("Notebook", 2, 4.50m),
    new LineItem("Pen", 3, 1.25m)
};

var values = new Dictionary<string, string>
{
    ["customer"] = "Ada",
    ["order"] = "1042",
    ["items"] = string.Join(Environment.NewLine, items.Select(item =>
        $"- {item.Quantity} x {item.Name} ({FormatPrice(item.Total)})")),
    ["total"] = FormatPrice(items.Sum(item => item.Total))
};

Console.Write(StringTemplate.Default.Fill(model, values));

static string FormatPrice(decimal amount) =>
    amount.ToString("F2", CultureInfo.InvariantCulture) + " USD";

record LineItem(string Name, int Quantity, decimal UnitPrice)
{
    public decimal Total => Quantity * UnitPrice;
}
