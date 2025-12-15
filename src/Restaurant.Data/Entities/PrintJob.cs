using System;

namespace Restaurant.Data.Entities
{
    public class PrintJob
    {
        public int Id { get; set; }

        // target printer
        public int PrinterId { get; set; }
        public Printer? Printer { get; set; }

        // optional related order
        public int? CommandeId { get; set; }

        // raw print payload (already templated)
        public string Payload { get; set; } = null!;

        // higher priority printed earlier
        public int Priority { get; set; } = 0;

        // queued | processing | printed | failed
        public string Status { get; set; } = "queued";

        // attempts count, used for backoff & retry rules
        public int Attempts { get; set; } = 0;

        // optional error message when failing
        public string? ErrorMessage { get; set; }

        // when job created/updated
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // next time allowed to try (for exponential backoff)
        public DateTime? NextTryAt { get; set; }

        // optional idempotency key to avoid duplicate jobs
        public string? UniqueKey { get; set; }
    }
}
