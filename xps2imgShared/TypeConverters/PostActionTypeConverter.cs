using Xps2Img.Shared.Enums;
using Xps2Img.Shared.Utils.System;

namespace Xps2Img.Shared.TypeConverters
{
    public class PostActionTypeConverter : FilterableEnumConverter<PostAction>
    {
        public static PostAction ChooseAction(PostAction currentAction, PostAction userAction) =>
            currentAction != PostAction.DoNothing
                ? currentAction
                : userAction;

        protected override bool IsValueVisible(PostAction value)
        {
            // ReSharper disable once SwitchStatementMissingSomeCases
            switch (value)
            {
                case PostAction.Shutdown:  return SystemManagement.CanShutdown;
                case PostAction.Sleep:     return SystemManagement.CanSleep;
                case PostAction.Hibernate: return SystemManagement.CanHibernate;
                case PostAction.LogOff:    return SystemManagement.CanLogOff;
            }

            return true;
        }
    }
}
