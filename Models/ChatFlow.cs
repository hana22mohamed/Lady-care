using System.Collections.Generic;

namespace ladycare.Models
{
    public class ChatOption
    {
        public string Label { get; set; } = string.Empty;
        public string? Next { get; set; }   // id of the next node, OR
        public string? Url { get; set; }    // a link (page, tel:, WhatsApp...)
    }

    public class ChatNode
    {
        public string Id { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public bool Urgent { get; set; }
        public List<ChatOption> Options { get; set; } = new List<ChatOption>();
    }

    /// <summary>
    /// Fixed (non-database) parts of the conversation.
    /// Hours, doctors, services and prices come from the database: see Services/ChatService.cs.
    /// </summary>
    public static class ChatFlow
    {
        public static ChatOption Go(string label, string next) => new ChatOption { Label = label, Next = next };
        public static ChatOption Link(string label, string url) => new ChatOption { Label = label, Url = url };
        public static ChatOption Menu => Go("Back to main menu", "start");

        static readonly Dictionary<string, ChatNode> Nodes = new Dictionary<string, ChatNode>
        {
            ["start"] = new ChatNode
            {
                Id = "start",
                Text = "Hello! I'm the clinic's automated assistant. What can I help you with?",
                Options =
                {
                    Go("Book an appointment", "book"),
                    Go("Opening hours", "hours"),
                    Go("Our doctors", "specs"),
                    Go("Services and prices", "services"),
                    Go("I have an urgent symptom", "urgent")
                }
            },

            ["book"] = new ChatNode
            {
                Id = "book",
                Text = "To book online, log in (or create a patient account), then choose your doctor and time.",
                Options =
                {
                    Link("Log in to book", "/Account/Login"),
                    Link("Create an account", "/Account/Register"),
                    Menu
                }
            },

            ["urgent"] = new ChatNode
            {
                Id = "urgent",
                Urgent = true,
                Text = "If this is an emergency (chest pain, trouble breathing, heavy bleeding, fainting, signs of stroke), call the ambulance on 123 or go to the nearest emergency room now. This chat can't assess symptoms.",
                Options = { Link("Call ambulance (123)", "tel:123"), Menu }
            }
        };

        /// <summary>Returns a fixed node, or null if the id is not one of them.</summary>
        public static ChatNode? Get(string? id)
        {
            return id != null && Nodes.TryGetValue(id, out var node) ? node : null;
        }
    }
}