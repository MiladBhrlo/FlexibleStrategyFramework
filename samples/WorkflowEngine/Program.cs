// Workflow context
using FlexibleStrategyFramework;
using FlexibleStrategyFramework.Abstractions;
using FlexibleStrategyFramework.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public class WorkflowContext : BaseContext
{
    public string WorkflowId { get; set; }
    public WorkflowType Type { get; set; }
    public string Initiator { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public WorkflowStatus Status { get; set; }
    public Dictionary<string, object> Input { get; set; } = new();
    public Dictionary<string, object> Output { get; set; } = new();
    public List<WorkflowStep> Steps { get; set; } = new();
    public string CurrentStep { get; set; }
    public List<Approval> Approvals { get; set; } = new();
    public List<Notification> Notifications { get; set; } = new();
}

public enum WorkflowType
{
    DocumentApproval,
    EmployeeOnboarding,
    PurchaseRequest,
    VacationRequest,
    IncidentManagement
}

public enum WorkflowStatus
{
    Draft,
    Submitted,
    InProgress,
    Approved,
    Rejected,
    Completed,
    Cancelled
}

public class WorkflowStep
{
    public string StepId { get; set; }
    public string Name { get; set; }
    public string Handler { get; set; }
    public StepStatus Status { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public Dictionary<string, object> Parameters { get; set; } = new();
    public Dictionary<string, object> Result { get; set; } = new();
}

public enum StepStatus
{
    Pending,
    InProgress,
    Completed,
    Failed,
    Skipped
}

public class Approval
{
    public string ApproverId { get; set; }
    public string ApproverName { get; set; }
    public string Role { get; set; }
    public bool? Decision { get; set; }
    public DateTime? DecisionTime { get; set; }
    public string Comments { get; set; }
    public int Level { get; set; }
}

public class Notification
{
    public string Recipient { get; set; }
    public string Type { get; set; }
    public string Message { get; set; }
    public DateTime SentAt { get; set; }
    public bool IsRead { get; set; }
}

public static class StepResultExtensions
{
    public static StepResult WithOutputData(this StepResult stepResult, string key, object value)
    {
        stepResult.OutputData ??= new System.Collections.Generic.Dictionary<string, object>();
        stepResult.OutputData[key] = value;
        return stepResult;
    }
}

// Workflow Strategies
public class WorkflowInitializationStrategy : IStrategyStep<WorkflowContext>
{
    public string StrategyName => "Workflow Initialization";
    public string StepName => "Initialization";
    public int Priority => 100;

    public async Task<StepResult> ExecuteAsync(WorkflowContext context)
    {
        Console.WriteLine($"Initializing {context.Type} workflow...");
        await Task.Delay(50);

        context.StartTime = DateTime.UtcNow;
        context.Status = WorkflowStatus.InProgress;
        context.CurrentStep = "Initialization";

        // Load workflow definition based on type
        var workflowDefinition = LoadWorkflowDefinition(context.Type);
        context.Steps = workflowDefinition;

        return StepResult.Success("Workflow initialized successfully")
            .WithOutputData("WorkflowDefinition", workflowDefinition)
            .WithOutputData("StartTime", context.StartTime);
    }

    private List<WorkflowStep> LoadWorkflowDefinition(WorkflowType type)
    {
        return type switch
        {
            WorkflowType.DocumentApproval => new List<WorkflowStep>
                {
                    new() { StepId = "VALIDATION", Name = "Document Validation", Handler = "ValidationHandler" },
                    new() { StepId = "REVIEW", Name = "Manager Review", Handler = "ReviewHandler" },
                    new() { StepId = "APPROVAL", Name = "Director Approval", Handler = "ApprovalHandler" },
                    new() { StepId = "FINALIZE", Name = "Document Finalization", Handler = "FinalizeHandler" }
                },
            WorkflowType.EmployeeOnboarding => new List<WorkflowStep>
                {
                    new() { StepId = "SETUP_ACCOUNT", Name = "Account Setup", Handler = "AccountSetupHandler" },
                    new() { StepId = "EQUIPMENT", Name = "Equipment Provisioning", Handler = "EquipmentHandler" },
                    new() { StepId = "TRAINING", Name = "Training Assignment", Handler = "TrainingHandler" },
                    new() { StepId = "WELCOME", Name = "Welcome Session", Handler = "WelcomeHandler" }
                },
            _ => new List<WorkflowStep>
                {
                    new() { StepId = "PROCESS", Name = "General Processing", Handler = "GeneralHandler" }
                }
        };
    }
}

public class ValidationStrategy : IStrategyStep<WorkflowContext>
{
    public string StrategyName => "Workflow Validation";
    public string StepName => "Validation";
    public int Priority => 200;

    public async Task<StepResult> ExecuteAsync(WorkflowContext context)
    {
        Console.WriteLine("Validating workflow input...");
        await Task.Delay(100);

        // Validate required input
        var missingFields = new List<string>();

        if (!context.Input.ContainsKey("title") || string.IsNullOrEmpty(context.Input["title"]?.ToString()))
            missingFields.Add("title");

        if (!context.Input.ContainsKey("description"))
            missingFields.Add("description");

        if (!context.Input.ContainsKey("priority"))
            missingFields.Add("priority");

        if (missingFields.Any())
        {
            return StepResult.Failure($"Missing required fields: {string.Join(", ", missingFields)}");
        }

        // Validate business rules
        var priority = context.Input["priority"]?.ToString();
        if (priority == "HIGH" && !context.Input.ContainsKey("justification"))
        {
            return StepResult.Success("Validation passed with warning")
                .WithOutputData("Warning", "High priority requests require justification")
                .WithOutputData("RequiresJustification", true);
        }

        var currentStep = context.Steps.FirstOrDefault(s => s.StepId == "VALIDATION");
        if (currentStep != null)
        {
            currentStep.Status = StepStatus.Completed;
            currentStep.CompletedAt = DateTime.UtcNow;
            currentStep.Result["ValidationResult"] = "Passed";
        }

        return StepResult.Success("Workflow validation passed");
    }
}

public class ApprovalStrategy : IStrategyStep<WorkflowContext>
{
    public string StrategyName => "Approval Processing";
    public string StepName => "Approval";
    public int Priority => 300;

    public async Task<StepResult> ExecuteAsync(WorkflowContext context)
    {
        Console.WriteLine("Processing approvals...");
        await Task.Delay(150);

        // Simulate approval logic
        var priority = context.Input["priority"]?.ToString() ?? "NORMAL";
        var amount = context.Input.TryGetValue("amount", out var amt) ? Convert.ToDecimal(amt) : 0;

        var approvals = new List<Approval>();

        // Determine required approval levels
        if (amount <= 1000)
        {
            // Single manager approval
            approvals.Add(new Approval
            {
                ApproverId = "MANAGER_001",
                ApproverName = "Manager One",
                Role = "Manager",
                Level = 1
            });
        }
        else if (amount <= 10000)
        {
            // Manager + Director approval
            approvals.Add(new Approval
            {
                ApproverId = "MANAGER_001",
                ApproverName = "Manager One",
                Role = "Manager",
                Level = 1
            });
            approvals.Add(new Approval
            {
                ApproverId = "DIRECTOR_001",
                ApproverName = "Director One",
                Role = "Director",
                Level = 2
            });
        }
        else
        {
            // Executive approval required
            approvals.Add(new Approval
            {
                ApproverId = "EXECUTIVE_001",
                ApproverName = "Executive One",
                Role = "Executive",
                Level = 3
            });
        }

        context.Approvals = approvals;

        // Simulate approval decisions (in real scenario, this would wait for user input)
        foreach (var approval in approvals)
        {
            approval.Decision = SimulateApprovalDecision(approval.Level, priority);
            approval.DecisionTime = DateTime.UtcNow;
            approval.Comments = approval.Decision.Value ? "Approved" : "Rejected - Requires more information";
        }

        var allApproved = approvals.All(a => a.Decision == true);

        if (!allApproved)
        {
            return StepResult.Failure("Workflow rejected during approval process")
                .WithOutputData("ApprovalResults", approvals)
                .WithOutputData("RejectionReason", "One or more approvers rejected");
        }

        var currentStep = context.Steps.FirstOrDefault(s => s.StepId == "APPROVAL");
        if (currentStep != null)
        {
            currentStep.Status = StepStatus.Completed;
            currentStep.CompletedAt = DateTime.UtcNow;
            currentStep.Result["ApprovalResults"] = approvals;
        }

        return StepResult.Success("All approvals granted")
            .WithOutputData("ApprovalResults", approvals)
            .WithOutputData("ApprovalCount", approvals.Count);
    }

    private bool SimulateApprovalDecision(int level, string priority)
    {
        // Simulate approval logic
        var random = new Random();
        var baseChance = 0.8; // 80% chance of approval

        if (priority == "HIGH")
            baseChance += 0.1; // Higher chance for high priority

        if (level > 1)
            baseChance -= 0.1 * (level - 1); // Higher levels are stricter

        return random.NextDouble() < baseChance;
    }
}

public class NotificationStrategy : IStrategyStep<WorkflowContext>
{
    public string StrategyName => "Notification";
    public string StepName => "Notification";
    public int Priority => 400;

    public async Task<StepResult> ExecuteAsync(WorkflowContext context)
    {
        Console.WriteLine("Sending notifications...");
        await Task.Delay(50);

        var notifications = new List<Notification>();

        // Notify initiator
        notifications.Add(new Notification
        {
            Recipient = context.Initiator,
            Type = "WorkflowUpdate",
            Message = $"Your {context.Type} workflow has reached step: {context.CurrentStep}",
            SentAt = DateTime.UtcNow
        });

        // Notify approvers if needed
        foreach (var approval in context.Approvals.Where(a => a.DecisionTime == null))
        {
            notifications.Add(new Notification
            {
                Recipient = approval.ApproverId,
                Type = "ApprovalRequest",
                Message = $"Approval required for {context.Type} workflow initiated by {context.Initiator}",
                SentAt = DateTime.UtcNow
            });
        }

        // Notify on completion
        if (context.Status == WorkflowStatus.Completed || context.Status == WorkflowStatus.Rejected)
        {
            notifications.Add(new Notification
            {
                Recipient = context.Initiator,
                Type = "WorkflowCompletion",
                Message = $"Your {context.Type} workflow has been {context.Status.ToString().ToLower()}",
                SentAt = DateTime.UtcNow
            });
        }

        context.Notifications = notifications;

        return StepResult.Success($"Sent {notifications.Count} notifications")
            .WithOutputData("Notifications", notifications);
    }
}

public class FinalizationStrategy : IStrategyStep<WorkflowContext>
{
    public string StrategyName => "Workflow Finalization";
    public string StepName => "Finalization";
    public int Priority => 500;

    public async Task<StepResult> ExecuteAsync(WorkflowContext context)
    {
        Console.WriteLine("Finalizing workflow...");
        await Task.Delay(50);

        context.EndTime = DateTime.UtcNow;
        context.Status = WorkflowStatus.Completed;
        context.CurrentStep = "Completed";

        // Aggregate output
        context.Output["WorkflowId"] = context.WorkflowId;
        context.Output["Duration"] = (context.EndTime.Value - context.StartTime).TotalSeconds;
        context.Output["StepsCompleted"] = context.Steps.Count(s => s.Status == StepStatus.Completed);
        context.Output["Approvals"] = context.Approvals;
        context.Output["NotificationsSent"] = context.Notifications.Count;

        // Mark all steps as completed
        foreach (var step in context.Steps.Where(s => s.Status == StepStatus.Pending))
        {
            step.Status = StepStatus.Completed;
            step.CompletedAt = DateTime.UtcNow;
        }

        return StepResult.Success("Workflow finalized successfully")
            .WithOutputData("FinalOutput", context.Output)
            .WithOutputData("CompletionTime", context.EndTime);
    }
}

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("=== Workflow Engine Sample ===");
        Console.WriteLine("Demonstrating complex workflow orchestration");
        Console.WriteLine();

        var services = new ServiceCollection();

        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        services.AddFlexibleStrategyFramework();

        // Register workflow strategies
        services.AddStrategy<WorkflowInitializationStrategy, WorkflowContext>();
        services.AddStrategy<ValidationStrategy, WorkflowContext>();
        services.AddStrategy<ApprovalStrategy, WorkflowContext>();
        services.AddStrategy<NotificationStrategy, WorkflowContext>();
        services.AddStrategy<FinalizationStrategy, WorkflowContext>();

        var serviceProvider = services.BuildServiceProvider();

        using var scope = serviceProvider.CreateScope();
        var pipeline = scope.ServiceProvider.GetRequiredService<IStrategyPipeline<WorkflowContext>>();

        // Test different workflow scenarios
        var workflows = new[]
        {
                new
                {
                    Type = WorkflowType.DocumentApproval,
                    Input = new Dictionary<string, object>
                    {
                        ["title"] = "Q4 Financial Report",
                        ["description"] = "Quarterly financial report for approval",
                        ["priority"] = "HIGH",
                        ["amount"] = 5000,
                        ["justification"] = "Required for board meeting"
                    }
                },
                new
                {
                    Type = WorkflowType.PurchaseRequest,
                    Input = new Dictionary<string, object>
                    {
                        ["title"] = "New Laptop Purchase",
                        ["description"] = "Purchase new laptop for new hire",
                        ["priority"] = "NORMAL",
                        ["amount"] = 1500,
                        ["category"] = "Equipment"
                    }
                },
                new
                {
                    Type = WorkflowType.VacationRequest,
                    Input = new Dictionary<string, object>
                    {
                        ["title"] = "Vacation Request",
                        ["description"] = "Annual leave request",
                        ["priority"] = "LOW",
                        ["duration"] = 10,
                        ["startDate"] = DateTime.Now.AddDays(30)
                    }
                }
            };

        foreach (var workflow in workflows)
        {
            Console.WriteLine();
            Console.WriteLine(new string('=', 60));
            Console.WriteLine($"Starting {workflow.Type} Workflow");
            Console.WriteLine($"Title: {workflow.Input["title"]}");
            Console.WriteLine(new string('-', 60));

            var context = new WorkflowContext
            {
                WorkflowId = $"WF-{Guid.NewGuid():N}",
                Type = workflow.Type,
                Initiator = "user@example.com",
                Input = workflow.Input,
                Status = WorkflowStatus.Draft
            };

            var config = new PipelineConfiguration
            {
                RequiredSteps = new List<string>
                    {
                        "Initialization",
                        "Validation",
                        "Approval",
                        "Notification",
                        "Finalization"
                    },
                StopOnFirstFailure = true,
                EnableParallelExecution = false, // Workflows are typically sequential
                Timeout = TimeSpan.FromMinutes(5)
            };

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var result = await pipeline.ExecuteAsync(context, config);
            stopwatch.Stop();

            Console.WriteLine();
            Console.WriteLine("=== Workflow Results ===");
            Console.WriteLine($"Workflow ID: {context.WorkflowId}");
            Console.WriteLine($"Status: {context.Status}");
            Console.WriteLine($"Success: {result.IsSuccess}");
            Console.WriteLine($"Duration: {stopwatch.Elapsed.TotalSeconds:F2} seconds");
            Console.WriteLine($"Steps Completed: {context.Steps.Count(s => s.Status == StepStatus.Completed)}/{context.Steps.Count}");
            Console.WriteLine($"Approvals Required: {context.Approvals.Count}");
            Console.WriteLine($"Approvals Granted: {context.Approvals.Count(a => a.Decision == true)}");
            Console.WriteLine($"Notifications Sent: {context.Notifications.Count}");

            if (result.Errors.Any())
            {
                Console.WriteLine("Errors:");
                foreach (var error in result.Errors)
                    Console.WriteLine($"  ❌ {error}");
            }

            // Show workflow steps
            Console.WriteLine("Workflow Steps:");
            foreach (var step in context.Steps)
            {
                var statusIcon = step.Status switch
                {
                    StepStatus.Completed => "✅",
                    StepStatus.Failed => "❌",
                    StepStatus.InProgress => "⏳",
                    _ => "⏸️"
                };

                Console.WriteLine($"  {statusIcon} {step.Name} ({step.Status})");
            }

            // Show approvals
            if (context.Approvals.Any())
            {
                Console.WriteLine("Approval Results:");
                foreach (var approval in context.Approvals)
                {
                    var decisionIcon = approval.Decision == true ? "✅" : "❌";
                    Console.WriteLine($"  {decisionIcon} {approval.Role} ({approval.ApproverName}): {approval.Comments}");
                }
            }

            // Show output summary
            Console.WriteLine("Workflow Output Summary:");
            Console.WriteLine($"  Duration: {context.Output.GetValueOrDefault("Duration")} seconds");
            Console.WriteLine($"  Steps Completed: {context.Output.GetValueOrDefault("StepsCompleted")}");
            Console.WriteLine($"  Notifications Sent: {context.Output.GetValueOrDefault("NotificationsSent")}");
        }

        Console.WriteLine();
        Console.WriteLine(new string('=', 60));
        Console.WriteLine("=== Sample Completed ===");
        Console.WriteLine("Key Takeaways:");
        Console.WriteLine("1. Workflow engine can orchestrate complex business processes");
        Console.WriteLine("2. Each step can have different handlers and conditions");
        Console.WriteLine("3. State is maintained across the entire workflow");
        Console.WriteLine("4. Notifications and approvals are integrated");
        Console.ReadKey();
    }
}