using Xps2Img.Shared.Enums;
using Xps2Img.Shared.Utils.System;

namespace Xps2Img.Shared.TypeConverters;

public sealed class PostActionTypeConverter : FilterableEnumConverter<PostAction>
{
    public static PostAction ChooseAction(PostAction currentAction, PostAction userAction) =>
        currentAction != PostAction.DoNothing
            ? currentAction
            : userAction;

    protected override bool IsValueVisible(PostAction value) =>
        value switch
        {
            PostAction.Shutdown  => SystemManagement.CanShutdown,
            PostAction.Sleep     => SystemManagement.CanSleep,
            PostAction.Hibernate => SystemManagement.CanHibernate,
            PostAction.LogOff    => SystemManagement.CanLogOff,
            _ => true
        };
}
