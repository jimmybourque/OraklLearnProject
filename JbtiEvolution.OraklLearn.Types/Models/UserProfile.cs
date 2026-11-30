using JbtiEvolution.OraklLearn.Types.Configuring;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    [DebuggerDisplay("UserId={UserId}, Name={LastName} {FirstName}, IsEnabled={IsEnabled}")]
    public class AdminUserProfile
    {
        [Required]
        [JsonPropertyName("tenantId")]
        public Guid TenantId { get; set; }

        [Required]
        [JsonPropertyName("objectId")]
        public Guid ObjectId { get; set; }

        [JsonPropertyName("isEnabled")]
        public bool IsEnabled { get; set; }

        [JsonPropertyName("events")]
        public List<UserProfileEvent> Events { get; set; } = [];

        [Required]
        [JsonPropertyName("firstname")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("lastname")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("userId")]
        public string UserId { get; set; } = string.Empty;

        [JsonPropertyName("collection")]
        public List<UserContent> Collection { get; set; } = [];

        [JsonPropertyName("finance")]
        [Required]
        public FinancialProfile Finance { get; set; } = new();

        [JsonPropertyName("creditsJustification")]
        public string? CreditsJustification { get; set; }
    }


    [DebuggerDisplay("UserId={UserId}, Name={LastName} {FirstName}, IsEnabled={IsEnabled}")]
    public class UserProfile
    {
        [JsonPropertyName("tenantId")]
        public Guid TenantId { get; set; }

        [JsonPropertyName("objectId")]
        public Guid ObjectId { get; set; }

        [JsonPropertyName("isEnabled")]
        public bool IsEnabled { get; set; }

        [JsonPropertyName("firstname")]
        public string FirstName { get; set; } = string.Empty;

        [JsonPropertyName("lastname")]
        public string LastName { get; set; } = string.Empty;

        [JsonPropertyName("events")]
        public List<UserProfileEvent> Events { get; set; } = [];

        [Required]
        [SwaggerSchema("The user ID that owns the exam should be in email format.")]
        [JsonPropertyName("userId")]
        public string UserId { get; set; }

        [SwaggerSchema("The list of all exam and book content accessible to the user.")]
        [JsonPropertyName("collection")]
        public List<UserContent> Collection { get; set; } = [];

        [SwaggerSchema("The cost profile for each type of processing.")]
        [JsonPropertyName("finance")]
        public FinancialProfile Finance { get; set; }

        [SwaggerSchema("Data structure policies for DTO models used by the user application.")]
        [JsonPropertyName("modelPolicies")]
        public ModelPolicies ModelPolicies { get; set; }
    }


    [DebuggerDisplay("Date={Date}, Message={Message}")]
    public class UserProfileEvent
    {
        [SwaggerSchema("The date and time when the event occurred.")]
        [JsonPropertyName("date")]
        public DateTime Date { get; set; }

        [SwaggerSchema("The description and details of the event.")]
        [JsonPropertyName("message")]
        public string Message { get; set; }

        [SwaggerSchema("The unique identifier of the transaction associated with the event, if it exists.")]
        [JsonPropertyName("transactionId")]
        public Guid? TransactionId { get; set; }

        [SwaggerSchema("The unique identifier of the trace associated with the event, if it exists.")]
        [JsonPropertyName("traceId")]
        public Guid? TraceId { get; set; }

        [JsonPropertyName("confirmedDate")]
        public DateTime? ConfirmedDate { get; set; }

        [JsonPropertyName("adminId")]
        public string? AdminId { get; set; }

        [JsonPropertyName("cost")]
        public int? Cost { get; set; }
    }


    [DebuggerDisplay("Title={Title}")]
    public class UserContent
    {
        [SwaggerSchema("The title of the content.")]
        [JsonPropertyName("title")]
        public string Title { get; set; }

        [SwaggerSchema("The unique identifier of the content.")]
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [SwaggerSchema("The date and time when the content was created.")]
        [JsonPropertyName("created")]
        public DateTime Created { get; set; }

        [SwaggerSchema("The type of content, which can be either a book or an exam.")]
        [JsonPropertyName("kind")]
        public ContentKinds Kind { get; set; }

        [SwaggerSchema("Indicates whether the content has been published.")]
        [JsonPropertyName("isPublished")]
        public bool IsPublished { get; set; }

        [SwaggerSchema("A link to catalog's content cannot be deleted or unpublished by the user because it is not the author.")]
        [JsonPropertyName("isCatalogLinked")]
        public bool IsCatalogLinked{ get; set; }
    }
}
