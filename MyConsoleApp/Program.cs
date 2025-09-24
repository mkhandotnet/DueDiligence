// See https://aka.ms/new-console-template for more information
using System.Runtime.CompilerServices;
using System.Text.Json;
using Spectre.Console;

// Console.WriteLine("Ticker Symbol?>");
// string tickerName = Console.ReadLine();

// Console.WriteLine("Year?");
// string year = Console.ReadLine();


// Console.WriteLine("Quarter?");
// string quarter = Console.ReadLine();

//  AnsiConsole.Markup("[red]This is red[/]");
//   AnsiConsole.MarkupLine(" Normal text [green]Green text[/] [bold blue]Bold Blue[/]");

string averagePriceOfStock = "";
string ffoPerUnitForQuarter = "";
string currentAnnualDistribution = "";
string navPerUnitForThisQuarter = ""; 

string tickerName = "NWH.UN";
string year = "2025";
string quarter = "3";
string filePath = CreateFolderAndFile(tickerName, year, quarter);
 
Console.WriteLine("Average price of the stock for the quarter?");
 averagePriceOfStock = Console.ReadLine();

Console.WriteLine("FFO Per unit of the quarter??");
ffoPerUnitForQuarter = Console.ReadLine();


Console.WriteLine("Current Annual Distribution???");
currentAnnualDistribution = Console.ReadLine();


Console.WriteLine("Nav per unit for this quarter");
navPerUnitForThisQuarter = Console.ReadLine();

double navApproach = (1 - (Convert.ToDouble(averagePriceOfStock) / Convert.ToDouble(navPerUnitForThisQuarter))) * 100;

// Console.WriteLine("AFFO per unit of the quarter?");
// string AFFOPerUnitOfQuarter = Console.ReadLine();

List<FFOPerUnitDisplay> display = FFOPerUnitArrayCalc();

PrintFFOPerUnitOutcome(display);
CalculateAndPrintExpectedPriceClosestToWhichCase(display);
PrintNAVApproach(navApproach);
SerializeFFOPerUnitDisplayList(new ToJsonSave(){FFOPerUnitDisplay = display}, filePath);
 

void PrintNAVApproach(double navApproach)
{
    
        AnsiConsole.Write(
        new Rule("[underline yellow]Net Asset Value Approach [/]")
            .Centered()
    );


    //Trades as a surplus to nav. 
    if (navApproach < 0)
    {
        Console.WriteLine("Trades as a suprlus to nav by " + Math.Abs(navApproach) + "%. THe market is willing to pay above the appraised value of the assets because it sees more than just liquidation value. ");
    }
    else if (navApproach == 0)
    {
        Console.WriteLine("Trades exactly at nav");

    }
    else
    {
        Console.WriteLine("Trades as a discount to nav by " + navApproach + "%, which means market doesnt believe management can realize the full stated NAV.");

    }
} 

void PrintFFOPerUnitOutcome( List<FFOPerUnitDisplay> display)
{
 
var table = new Table();
table.AddColumn("Notes");
table.AddColumn("FFO Per Unit");
table.AddColumn("P/FFO Multiple");
table.AddColumn("Implied Price");
table.AddColumn("Plausible Distribution");
table.AddColumn("Calculation");
    //Dividend stuff: 
table.AddColumn("Dividend Yield");
table.AddColumn("Payout Ratio (Using FFO)");


    foreach (var item in display)
    {
        table.AddRow(
            item.Notes ?? "",
            item.FFOPerUnit.ToString("F"),
            item.PriceToFFOMultiple.ToString("F"),
            item.ImpliedPrice.ToString("F"),
            item.PlaustibleDistribution.ToString(),
            item.Calculation.ToString("F"),
            item.DividendYield.ToString("F"),
            item.PayoutRatioFFO.ToString("F")

        );
    }

AnsiConsole.Write(
    new Rule("[underline yellow]Probabilities of FFO/Unit & Dividend Yields and Payout Ratio[/]")
        .Centered()
);


    var expectedPriceSum = display.Sum(x => x.Calculation);
AnsiConsole.Write(table);
    //--Footer Row for expected price ---
    // Add a visual separator
    AnsiConsole.Write(
        new Rule("[underline yellow]Probability-weighted implied price [/]")
            .Centered()
    );

    var footer = new Table();
footer.Border = TableBorder.Heavy;
footer.AddColumn("Summary");
footer.AddColumn("Value");

 footer.AddRow("[bold yellow]Expected Price[/]", $"[green]{expectedPriceSum}[/]");

AnsiConsole.Write(footer);

//CalculateAndPrintExpectedPriceClosestToWhichCase(display);
//----
}

void CalculateAndPrintExpectedPriceClosestToWhichCase(List<FFOPerUnitDisplay> display)
{
    double expectedPriceSum = display.Sum(x => x.Calculation);
    double? leastVar = null;
    int? leastVarIndex = null;

    FFOPerUnitDisplay result = null;
    // foreach (FFOPerUnitDisplay thing in display)
    foreach (var item in display.Select((FFOPerUnitDisplay, index) => new { Display = FFOPerUnitDisplay, Index = index }))
    {
        double variance = Math.Abs(item.Display.ImpliedPrice - expectedPriceSum);
        if (!leastVar.HasValue)
        {
            leastVar = variance;
            leastVarIndex = item.Index;
            result = item.Display;
        }

        if (variance < leastVar)
        {
            leastVar = variance;
            leastVarIndex = item.Index;
            result = item.Display;


        }
    }

    Console.WriteLine("The market sees that it would match with " + result.Notes + " - Implied Price: " + result.ImpliedPrice);

}



List<FFOPerUnitDisplay> FFOPerUnitArrayCalc()
{
    double currentFFOPerUnit = Convert.ToDouble(ffoPerUnitForQuarter);
    double priceToFFOMultiple = Convert.ToDouble(averagePriceOfStock) / (currentFFOPerUnit * 4); //* 4 because annualized.
    double annualizedFFOPerUnit = currentFFOPerUnit * 4; 

    double downsideCase = Math.Floor(currentFFOPerUnit / 10) * 10;
    double baseCase = currentFFOPerUnit;
    double nextCase = Math.Ceiling(currentFFOPerUnit / 10) * 10;

    List<FFOPerUnitDisplay> FFOPerUnitProbabilitiesTable = new List<FFOPerUnitDisplay>();

    FFOPerUnitProbabilitiesTable.Add(new FFOPerUnitDisplay()
    {
        Notes = "Downside Case",
        FFOPerUnit = Math.Round((annualizedFFOPerUnit - .1) / .05) * .05,
        PriceToFFOMultiple = priceToFFOMultiple,
        PlaustibleDistribution = 20,
        CurrentAnnualDistribution = Convert.ToDouble(currentAnnualDistribution)
    });

    FFOPerUnitProbabilitiesTable.Add(new FFOPerUnitDisplay()
    {
        Notes = "Base Case",
        FFOPerUnit = annualizedFFOPerUnit,
        PriceToFFOMultiple = priceToFFOMultiple,
        PlaustibleDistribution = 25,
        CurrentAnnualDistribution = Convert.ToDouble(currentAnnualDistribution)
    });


    FFOPerUnitProbabilitiesTable.Add(new FFOPerUnitDisplay()
    {
        Notes = "Upper Case 1",
        FFOPerUnit = (Math.Ceiling(annualizedFFOPerUnit / .10) * .10),
        PriceToFFOMultiple = priceToFFOMultiple,
        PlaustibleDistribution = 30,
        CurrentAnnualDistribution = Convert.ToDouble(currentAnnualDistribution)
    });


    FFOPerUnitProbabilitiesTable.Add(new FFOPerUnitDisplay()
    {
        Notes = "Upper Case 2",
        FFOPerUnit = Math.Round((annualizedFFOPerUnit + 0.10) / .05) * .05,
        PriceToFFOMultiple = priceToFFOMultiple,
        PlaustibleDistribution = 15,
        CurrentAnnualDistribution = Convert.ToDouble(currentAnnualDistribution)
    });

    FFOPerUnitProbabilitiesTable.Add(new FFOPerUnitDisplay()
    {
        Notes = "Upper Case 3",
        FFOPerUnit = Math.Round((annualizedFFOPerUnit + 0.20) / .05) * .05,
        PriceToFFOMultiple = priceToFFOMultiple,
        PlaustibleDistribution = 10,
        CurrentAnnualDistribution = Convert.ToDouble(currentAnnualDistribution)
    });

    return FFOPerUnitProbabilitiesTable;
    
}


string CreateFolderAndFile(string ticker, string year, string quarter)
{
    // Build paths
    string basePath = Directory.GetCurrentDirectory(); // or wherever you want
    string tickerPath = Path.Combine(basePath, ticker);
    string yearPath = Path.Combine(tickerPath, year.ToString());
    string filePath = Path.Combine(yearPath, quarter + ".json");

    // Ensure folder structure exists
    Directory.CreateDirectory(yearPath); // Creates ticker + year folders if missing

    // Ensure file exists
    if (!File.Exists(filePath))
    {
        File.WriteAllText(filePath, "{}"); // create with empty JSON object
        Console.WriteLine($"Created: {filePath}");
    }
    else
    {
        Console.WriteLine($"File already exists: {filePath}");
    }
    return filePath;
}

void SerializeFFOPerUnitDisplayList(ToJsonSave toSave, string filePath)
{
    string json = JsonSerializer.Serialize(toSave, new JsonSerializerOptions
    {
        WriteIndented = true // pretty-print for readability
    });

    // Save to file
    File.WriteAllText(filePath, json);


}

List<FFOPerUnitDisplay> DeserializeFFOPerUnitDisplayList(string filePath)
{
    // Read JSON from file
string json = File.ReadAllText(filePath);

// Deserialize into a List
return JsonSerializer.Deserialize<List<FFOPerUnitDisplay>>(json);

 
}



public class ToJsonSave()
{
    public List<FFOPerUnitDisplay> FFOPerUnitDisplay { get; set; }
    public double ExpectedPrice => FFOPerUnitDisplay.Sum(x => x.Calculation);
}

public class FFOPerUnitDisplay()
{
    public double FFOPerUnit { get; set; }
    public double PriceToFFOMultiple { get; set; }
    public double ImpliedPrice => FFOPerUnit * PriceToFFOMultiple;
    public int PlaustibleDistribution { get; set; }
    public double Calculation => Convert.ToDouble(PlaustibleDistribution) / 100.00 * ImpliedPrice;
    public string? Notes { get; set; }

    public double CurrentAnnualDistribution { get; set; }
    public double DividendYield => CurrentAnnualDistribution / ImpliedPrice * 100;
    public double PayoutRatioFFO => (CurrentAnnualDistribution / (FFOPerUnit)) * 100;


} 

