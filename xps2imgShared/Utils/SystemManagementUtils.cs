using System;

using Xps2Img.Shared.Enums;
using Xps2Img.Shared.Utils.System;

namespace Xps2Img.Shared.Utils;

public static class SystemManagementUtils
{
    private static ShutdownType PostActionToShutdownType(PostAction shutdownType) =>
        shutdownType switch
        {
            PostAction.Exit      => ShutdownType.Exit,
            PostAction.Hibernate => ShutdownType.ForcedHibernate,
            PostAction.LogOff    => ShutdownType.ForcedLogOff,
            PostAction.Reboot    => ShutdownType.ForcedReboot,
            PostAction.Shutdown  => ShutdownType.ForcedShutdown,
            PostAction.Sleep     => ShutdownType.ForcedSleep,
            _ => throw new InvalidOperationException()
        };

    public static void Shutdown(PostAction shutdownType)
    {
        if (shutdownType == PostAction.DoNothing)
        {
            return;
        }
        #if DEBUG
        global::System.Diagnostics.Debug.WriteLine("SHUTDOWN TYPE: " + shutdownType);
        if (PostActionToShutdownType(shutdownType) == ShutdownType.Exit)
        #endif
        SystemManagement.Shutdown(PostActionToShutdownType(shutdownType));
    }
}
