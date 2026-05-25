using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class ActivityScheduleConfigFile
{
    [Browsable(false)]
    public int Version { get; set; } = 1;
    [Display(Name = "启用定时广播")]
    public bool Enabled { get; set; } = true;
    [Display(Name = "广播条目")]
    public List<ActivityBroadcastDef> Broadcasts { get; set; } = [];
    [Display(Name = "日常提醒(20:00)")]
    public DailyReminderScheduleDef DailyReminder { get; set; } = new();
    [Display(Name = "后台玩法 Tick")]
    public List<BackgroundTickDef> BackgroundTicks { get; set; } = [];
}

public sealed class BackgroundTickDef
{
    [Display(Name = "类型")]
    public string Kind { get; set; } = "";
    [Display(Name = "启用")]
    public bool Enabled { get; set; } = true;
    [Display(Name = "间隔(分钟)")]
    public int IntervalMinutes { get; set; } = 1;
}

public sealed class DailyReminderScheduleDef
{
    [Display(Name = "启用")]
    public bool Enabled { get; set; } = true;
    [Display(Name = "主键")]
    public string Key { get; set; } = "daily_reminder";
    [Display(Name = "星期(-1=每天)")]
    public int DayOfWeek { get; set; } = -1;
    [Display(Name = "小时(北京时间)")]
    public int Hour { get; set; } = 20;
    [Display(Name = "分钟")]
    public int Minute { get; set; }
    [Display(Name = "每日仅一次")]
    public bool OncePerDay { get; set; } = true;
}

public sealed class ActivityBroadcastDef
{
    [Display(Name = "主键")]
    [ReadOnly(true)]
    public string Key { get; set; } = "";
    [Display(Name = "星期(0=日)")]
    public int DayOfWeek { get; set; }
    [Display(Name = "小时(北京时间)")]
    public int Hour { get; set; }
    [Display(Name = "分钟")]
    public int Minute { get; set; }
    [Display(Name = "广播文案")]
    public string Message { get; set; } = "";
    [Display(Name = "每日仅一次")]
    public bool OncePerDay { get; set; } = true;
}
