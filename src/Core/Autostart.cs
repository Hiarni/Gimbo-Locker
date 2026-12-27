using System.Security.Principal;

namespace GimboLocker;

/// <summary>A logon task with highest privileges starts the admin program without a UAC prompt, one task per Windows account.</summary>
public sealed class Autostart(string exe)
{
    static readonly string TaskName = $"Gimbo Locker ({Environment.UserName})";
    const string OldTaskName = "Gimbo Locker";   // former task shared by all accounts (they overwrote each other)
    bool oldTaskMine;   // only a shared task of this account is taken over or deleted

    // a folder like Downloads is writable without admin rights: whoever swaps the EXE there would start as admin at every sign-in
    public bool Allowed => exe.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + "\\", StringComparison.OrdinalIgnoreCase);

    /// <summary>The task scheduler is the truth (it can be changed outside the program). Takes over this account's shared task.</summary>
    public async Task<bool> Read()
    {
        var task = await Query(TaskName);
        if (task.ExitCode == 0) return true;
        var old = await Query(OldTaskName);
        oldTaskMine = old.ExitCode == 0 && IsMine(old.Output);
        if (!oldTaskMine || !Allowed) return oldTaskMine;
        if (await Set(true) is not null) return true;
        await Shell.Run(Shell.System("schtasks.exe"), $"/Delete /TN \"{OldTaskName}\" /F");
        oldTaskMine = false;
        return true;
    }

    static Task<(int ExitCode, string Output)> Query(string name) => Shell.Run(Shell.System("schtasks.exe"), $"/Query /TN \"{name}\" /XML");

    /// <summary>null = done, otherwise the reason. The task stores the EXE path.</summary>
    public async Task<string?> Set(bool on)
    {
        var result = await Shell.PowerShell(on
            ? "$u = \"$env:USERDOMAIN\\$env:USERNAME\"\n" +
              "$a = New-ScheduledTaskAction -Execute $env:GL_EXE\n" +
              "$t = New-ScheduledTaskTrigger -AtLogOn -User $u\n" +
              "$p = New-ScheduledTaskPrincipal -UserId $u -LogonType Interactive -RunLevel Highest\n" +
              "$s = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit 0\n" +
              "Register-ScheduledTask -TaskName $env:GL_TASK -Action $a -Trigger $t -Principal $p -Settings $s -Force | Out-Null; 'RESULT:ok'"
            : $"Get-ScheduledTask -TaskName $env:GL_TASK{(oldTaskMine ? $", '{OldTaskName}'" : "")} -ErrorAction SilentlyContinue | Unregister-ScheduledTask -Confirm:$false; 'RESULT:ok'",
            ("GL_EXE", exe), ("GL_TASK", TaskName));
        return result.Output.Contains("RESULT:ok") ? null : Shell.Trim(result.Output);
    }

    // the task XML names its account in <UserId> as "DOMAIN\name" or as the account's SID, depending on how it was created
    internal static bool IsMine(string taskXml) =>
        taskXml.Contains($"<UserId>{Environment.UserDomainName}\\{Environment.UserName}</UserId>", StringComparison.OrdinalIgnoreCase) ||
        taskXml.Contains($"<UserId>{WindowsIdentity.GetCurrent().User?.Value}</UserId>", StringComparison.OrdinalIgnoreCase);
}
