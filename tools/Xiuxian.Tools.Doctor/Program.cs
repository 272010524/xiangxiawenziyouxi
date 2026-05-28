using Xiuxian.Tools.Doctor;

var context = DoctorContext.CreateDefault();
var command = args.FirstOrDefault()?.Trim().ToLowerInvariant() ?? "check";

IDoctorCommand runner = command switch
{
    "check" => new CheckCommand(),
    "stats" => new StatsCommand(),
    "validate-commands" => new ValidateCommandsCommand(),
    "validate-config" => new ValidateConfigCommand(),
    "validate-files" => new ValidateFilesCommand(),
    _ => new HelpCommand()
};

try
{
    var result = await runner.ExecuteAsync(context, args.Skip(1).ToArray(), CancellationToken.None);
    return result;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"[doctor] FATAL: {ex}");
    return 2;
}
