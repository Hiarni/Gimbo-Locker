using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

namespace GimboLocker;

/// <summary>
/// File work in the settings folder without administrator rights. The folder is the user's: any program of theirs could
/// lead it, or a file in it, elsewhere (a junction) and have Gimbo Locker write there. This way only what the account
/// may do by itself succeeds, and a folder moved on purpose goes on working.
/// The shares of this very PC (\\localhost\C$) go by the sign-in, not by the rights given up, and a link can lead there:
/// so there is no way into the network either, unless the settings folder itself lies on a network drive.
/// </summary>
static class UserRights
{
    // (a failure is not kept: the next access tries again, never with full rights instead)
    static readonly Lazy<SafeAccessTokenHandle> local = new(() => Create(false), LazyThreadSafetyMode.PublicationOnly);
    static readonly Lazy<SafeAccessTokenHandle> network = new(() => Create(true), LazyThreadSafetyMode.PublicationOnly);

    /// <summary>Only file work inside, nothing awaited: no programs started, no autostart task.</summary>
    public static T Run<T>(string folder, Func<T> work) =>
        WindowsIdentity.RunImpersonated(IsOnNetwork(folder) && !WindowsIdentity.RunImpersonated(network.Value, () => IsOnOwnShare(folder)) ? network.Value : local.Value, work);

    public static void Run(string folder, Action work) => Run(folder, () => { work(); return true; });

    /// <summary>This program's token without what makes it an administrator's: the group only denies, no privileges, medium integrity.</summary>
    static SafeAccessTokenHandle Create(bool withNetwork)
    {
        using var me = WindowsIdentity.GetCurrent(TokenAccessLevels.Query | TokenAccessLevels.Duplicate | TokenAccessLevels.AssignPrimary | TokenAccessLevels.Impersonate | TokenAccessLevels.AdjustDefault);
        var user = me.User ?? throw new InvalidOperationException("Account unknown");
        var pinned = new List<GCHandle>();
        SidAndAttributes Sid(SecurityIdentifier sid, uint attributes = 0)
        {
            var bytes = new byte[sid.BinaryLength];
            sid.GetBinaryForm(bytes, 0);
            pinned.Add(GCHandle.Alloc(bytes, GCHandleType.Pinned));
            return new() { Sid = pinned[^1].AddrOfPinnedObject(), Attributes = attributes };
        }
        try
        {
            // let in only by its own user and groups: changes nothing on the drives of this PC, but Windows keeps such a token out of every share
            SidAndAttributes[] only = withNetwork ? [] : [Sid(user), .. (me.Groups ?? []).OfType<SecurityIdentifier>().Where(g => !g.Value.StartsWith("S-1-16-")).Select(g => Sid(g))];
            const uint disableMaxPrivilege = 1, luaToken = 4;
            if (!CreateRestrictedToken(me.AccessToken, disableMaxPrivilege | luaToken, 0, 0, 0, 0, only.Length, only, out var token)) throw new Win32Exception();

            const int tokenOwner = 4, tokenIntegrityLevel = 25;
            var medium = Sid(new("S-1-16-8192"), 0x20);
            var owner = Sid(user);   // new files belong to the user, not to the administrators
            if (!SetTokenInformation(token, tokenIntegrityLevel, ref medium, Marshal.SizeOf<SidAndAttributes>()) || !SetTokenInformation(token, tokenOwner, ref owner, IntPtr.Size))
            {
                var error = new Win32Exception();
                token.Dispose();
                throw error;
            }
            return token;
        }
        finally { pinned.ForEach(p => p.Free()); }
    }

    /// <summary>By its name; where a link leads does not count.</summary>
    internal static bool IsOnNetwork(string folder) =>
        folder.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)
        || (folder.StartsWith(@"\\") ? !folder.StartsWith(@"\\?\") && !folder.StartsWith(@"\\.\") : folder is [_, ':', ..] && new DriveInfo(folder[..2]).DriveType == DriveType.Network);

    /// <summary>On a share of this PC, or that cannot be told now (then no access would succeed either).</summary>
    internal static bool IsOnOwnShare(string folder)
    {
        for (string? dir = folder; !string.IsNullOrEmpty(dir); dir = Path.GetDirectoryName(dir))
        {
            const uint readAttributes = 0x80, shareAll = 7, openExisting = 3, backupSemantics = 0x02000000;
            using var handle = CreateFile(dir, readAttributes, shareAll, 0, openExisting, backupSemantics, 0);
            if (handle.IsInvalid)
            {
                if (Marshal.GetLastPInvokeError() is 2 or 3) continue;   // not made yet: the folder it will be made in
                return true;
            }
            const int remoteProtocolInfo = 13, flags = 4, loopback = 1;
            var info = new int[29];   // FILE_REMOTE_PROTOCOL_INFO; not available for a folder on a drive of this PC
            return GetFileInformationByHandleEx(handle, remoteProtocolInfo, info, info.Length * sizeof(int)) && (info[flags] & loopback) != 0;
        }
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SidAndAttributes { public IntPtr Sid; public uint Attributes; }

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool CreateRestrictedToken(SafeAccessTokenHandle token, uint flags, int disableCount, IntPtr disable, int deleteCount, IntPtr delete, int restrictCount, SidAndAttributes[] restrict, out SafeAccessTokenHandle limited);
    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool SetTokenInformation(SafeAccessTokenHandle token, int what, ref SidAndAttributes value, int length);
    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int what, [Out] int[] info, int length);
}
