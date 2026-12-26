namespace SubTerra.App.Drone.Dialogue
{
    public sealed class DroneDialogueResult
    {
        public string TemplateId { get; }
        private readonly System.Func<string> render;
        private readonly string text;
        public string Text => render != null ? render() : text;
        public bool IsSuppressed { get; }
        public bool UsedFallback { get; }
        public bool IsUrgent { get; }

        public DroneDialogueResult(string templateId, bool isUrgent, System.Func<string> render, bool usedFallback = false)
            : this(templateId, string.Empty, false, usedFallback, isUrgent)
        {
            this.render = render;
        }

        public DroneDialogueResult(
            string templateId,
            string text,
            bool isSuppressed,
            bool usedFallback,
            bool isUrgent = false)
        {
            TemplateId = templateId ?? string.Empty;
            this.text = text ?? string.Empty;
            IsSuppressed = isSuppressed;
            UsedFallback = usedFallback;
            IsUrgent = isUrgent;
        }
    }
}
