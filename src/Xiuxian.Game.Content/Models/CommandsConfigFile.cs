using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class CommandsConfigFile
{
    [Browsable(false)]
    public int Version { get; set; } = 1;
    [Display(Name = "说明")]
    public string Note { get; set; } = "";
    [Display(Name = "指令列表")]
    public List<CommandEntryDef> Commands { get; set; } = [];
}

public sealed class CommandEntryDef
{
    [Display(Name = "指令名")]
    public string Name { get; set; } = "";
    [Display(Name = "处理器")]
    public string Handler { get; set; } = "";
    [Display(Name = "帮助说明")]
    public string Help { get; set; } = "";
    [Display(Name = "别名")]
    public List<string> Aliases { get; set; } = [];
}
