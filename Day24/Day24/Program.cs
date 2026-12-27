var programInstructions = File.ReadAllLines("input.txt");

var subPrograms = SplitForInput(programInstructions).Select((instructions, i) => new SubProgram(i, instructions)).ToList();

var diff = subPrograms.SelectMany(p => p.Instructions.Select((line, i) => new { line, i }))
	.GroupBy(x => x.i)
	.Select(g => (g.Key, g.Select(gg => gg.line).Distinct().ToList()))
	.ToList();

Console.WriteLine("Deduplicated subprograms: ");
foreach (var instructionNo in diff)
{
	Console.WriteLine(string.Join(" | ", instructionNo.Item2));
}

Console.WriteLine();
Console.WriteLine("Validator will increase in: " + subPrograms.Where(s => !s.MayDecrease).Count() + " subprograms");
Console.WriteLine("Validator may decrease in: " + subPrograms.Where(s => s.MayDecrease).Count() + " subprograms");
Console.WriteLine();

var subProgramPairs = FindSubProgramPairs(subPrograms);
var inputPairs = subProgramPairs.SelectMany(sp => FindInputPairs(sp.Increasing, sp.Decreasing)).ToList();
var highestPairs = inputPairs.GroupBy(i => i.Input1No)
	.Select(g => g.OrderByDescending(i => i.Input1Val).ThenByDescending(i => i.Input2Val).First())
	.ToList();

Console.WriteLine("1: " + GetNumber(highestPairs));

var lowestPairs = inputPairs.GroupBy(i => i.Input1No)
	.Select(g => g.OrderBy(i => i.Input1Val).ThenBy(i => i.Input2Val).First())
	.ToList();

Console.WriteLine("2: " + GetNumber(lowestPairs));

static List<SubProgramPair> FindSubProgramPairs(List<SubProgram> subPrograms)
{
	var stack = new Stack<SubProgram>();
	var pairs = new List<SubProgramPair>();

	foreach (var program in subPrograms)
	{
		if (program.MayDecrease)
		{
			pairs.Add(new SubProgramPair(stack.Pop(), program));
		}
		else
		{
			stack.Push(program);
		}
	}

	return pairs;
}

static IEnumerable<InputPair> FindInputPairs(SubProgram increasing, SubProgram decreasing)
{
	var zValues = new List<long>();
	for (int incV = 1; incV <= 9; incV++)
	{
		var zValue = RunProgram(GetInput(incV), GetVariables(0), increasing.Instructions);
		for (int decV = 1; decV <= 9; decV++)
		{
			var newZValue = RunProgram(GetInput(decV), GetVariables(zValue), decreasing.Instructions);
			if (newZValue == 0)
			{
				yield return new InputPair(increasing.InputNo, incV, decreasing.InputNo, decV);
			}
		}
	}
}

static string GetNumber(List<InputPair> pairs)
{
	var result = "";
	for (int i = 0; i < 14; i++)
	{
		var match = pairs.First(p => p.Input1No == i || p.Input2No == i);
		result += match.Input1No == i ? match.Input1Val : match.Input2Val;
	}

	return result;
}

static Queue<long> GetInput(long i)
	=> new Queue<long>([i]);

static long RunProgram(Queue<long> input, Dictionary<string, long> variables, IEnumerable<string> instructions)
{
	foreach (var i in instructions)
	{
		var parts = i.Split(' ');
		var result = parts[1];
		var left = variables[parts[1]];
		var right = parts[0] != "inp"
			? long.TryParse(parts[2], out var constant) ? constant : variables[parts[2]]
			: 0; // not used;

		variables[parts[1]] = parts[0] switch
		{
			"inp" => input.Dequeue(),
			"add" => variables[parts[1]] + right,
			"mul" => variables[parts[1]] * right,
			"div" => Convert.ToInt64(Math.Round((decimal)variables[parts[1]] / right, MidpointRounding.ToZero)),
			"mod" => variables[parts[1]] % right,
			"eql" => variables[parts[1]] == right ? 1 : 0,
			_ => throw new Exception()
		};
	}

	return variables["z"];
}

static IEnumerable<List<string>> SplitForInput(string[] programInstructions)
{
	var subProgram = new List<string>();
	foreach (string line in programInstructions)
	{
		if (line.Contains("inp") && subProgram.Count != 0)
		{
			yield return subProgram;
			subProgram = new List<string>();
		}

		subProgram.Add(line);
	}

	yield return subProgram;
}

static Dictionary<string, long> GetVariables(long zValue)
{
	return new Dictionary<string, long>()
	{
		{ "w", 0 },
		{ "x", 0 },
		{ "y", 0 },
		{ "z", zValue },
	};
}

record InputPair(int Input1No, long Input1Val, int Input2No, long Input2Val);
record SubProgramPair(SubProgram Increasing, SubProgram Decreasing);
record SubProgram(int InputNo, List<string> Instructions)
{
	public bool MayDecrease = HasZDivision(Instructions);

	private static bool HasZDivision(List<string> instructions)
		=> instructions.Contains("div z 26");
}