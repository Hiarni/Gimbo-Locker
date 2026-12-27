using System.Security.Principal;

namespace GimboLocker;

/// <summary>A logon task with highest privileges starts the admin program without a UAC prompt, one task per Windows account.</summary>
public sealed class Autostart(string exe)
{
    static readonly string TaskName = $"Gimbo Locker ({Environment.UserName})";
    const string OldTaskName = "Gimbo Locker";   // former task shared by all accounts (they overwrote each other)
    bool oldTaskMine;   // only a shared task of this account is taken over or deleted

    // replaced together by the self-test, which must never touch a real task
    internal Func<string, Task<(int ExitCode, string Output)>> Schtasks = args => Shell.Run(Shell.System("schtasks.exe"), args);
    internal Func<string, (string, string)[], Task<(int ExitCode, string Output)>> PowerShell = Shell.PowerShell;

    // a folder like Downloads is writable without admin rights: whoever swaps the EXE there would start as admin at every sign-in
    public bool Allowed => exe.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + "\\", StringComparison.OrdinalIgnoreCase);

    /// <summary>The task scheduler is the truth (it can be changed outside the program). Takes over this account's shared task.</summary>
    public async Task<bool> Read()
    {
        var (task, old) = (await Query(TaskName), await Query(OldTaskName));
        oldTaskMine = old.ExitCode == 0 && IsMine(old.Output);
        bool on = IsEnabled(task.ExitCode == 0 ? task.Output : old.Output);
        if (!oldTaskMine) return task.ExitCode == 0 && on;
        if (!Allowed) return on;   // only the installed program changes anything here, never the self-test or a portable EXE
        if (task.ExitCode != 0 && (!on || await Set(true) is not null)) return on;
        // also when a former takeover ended between the two steps
        oldTaskMine = (await Schtasks($"/Delete /TN \"{OldTaskName}\" /F")).ExitCode != 0;
        return on;
    }

    Task<(int ExitCode, string Output)> Query(string name) => Schtasks($"/Query /TN \"{name}\" /XML");

    /// <summary>null = done, otherwise the reason. The task stores the EXE path.</summary>
    public async Task<string?> Set(bool on)
    {
        var result = await PowerShell(Script(on, oldTaskMine), [("GL_EXE", exe), ("GL_TASK", TaskName)]);
        return result.Output.Contains("RESULT:ok") ? null : Shell.Trim(result.Output);
    }

    internal static string Script(bool on, bool oldTaskToo) => OkOnlyIfDone(on
            ? "$u = \"$env:USERDOMAIN\\$env:USERNAME\"; " +
              "$a = New-ScheduledTaskAction -Execute $env:GL_EXE; " +
              "$t = New-ScheduledTaskTrigger -AtLogOn -User $u; " +
              "$p = New-ScheduledTaskPrincipal -UserId $u -LogonType Interactive -RunLevel Highest; " +
              "$s = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit 0; " +
              "Register-ScheduledTask -TaskName $env:GL_TASK -Action $a -Trigger $t -Principal $p -Settings $s -Force | Out-Null"
            : $"Get-ScheduledTask -TaskName $env:GL_TASK{(oldTaskToo ? $", '{OldTaskName}'" : "")} -ErrorAction SilentlyContinue | Unregister-ScheduledTask -Confirm:$false");

    /// <summary>One line, because PowerShell runs stdin line by line and goes on after an error.</summary>
    internal static string OkOnlyIfDone(string script) => $"try {{ $ErrorActionPreference = 'Stop'; {script}; 'RESULT:ok' }} catch {{ $_.Exception.Message }}";

    /// <summary>The task or its trigger can be switched off in the Task Scheduler.</summary>
    internal static bool IsEnabled(string taskXml) => !taskXml.Contains("<Enabled>false</Enabled>", StringComparison.OrdinalIgnoreCase);

    // the task XML names its account in <UserId> as "DOMAIN\name" or as the account's SID, depending on how it was created
    internal static bool IsMine(string taskXml) =>
        taskXml.Contains($"<UserId>{Environment.UserDomainName}\\{Environment.UserName}</UserId>", StringComparison.OrdinalIgnoreCase) ||
        taskXml.Contains($"<UserId>{WindowsIdentity.GetCurrent().User?.Value}</UserId>", StringComparison.OrdinalIgnoreCase);
}
