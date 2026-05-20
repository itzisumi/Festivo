using Microsoft.AspNetCore.Mvc;

namespace NotificationService.Controllers;

public class NotificationController:ControllerBase
{
    public struct _event
    {
        public _event(string type, DateTimeOffset? DateTimeOffset, string description)
        {
            this.type = type;
            this.DateTimeOffset = DateTimeOffset;
            this.description = description;
        }
        public string type;
        public DateTimeOffset? DateTimeOffset;
        private string description ;
    }
    public static List<_event> _events=new List<_event>();

    public ActionResult<IEnumerable<_event>> GetNotifications()
    {
        return Ok(_events);
    }
}