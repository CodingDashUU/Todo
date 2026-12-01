using System.Net;
using System.Net.Mail;
using System.Reflection;
using TickerQ.DependencyInjection;
using Washu.Framework.Extensions;
using Washu.Framework.Identity.Users;
using Washu.Todo.Components;
using Washu.Todo.Persistence;
using Washu.Todo.TodoList;

await WebApplication.BuildAndRunApplicationAsync<TodoDbContext, App>(args, configureOptions: options =>
{
    options.CronJobs = [new CronJobRequest(nameof(DeleteTodoListJob), "0 0 0 * * *", TimeSpan.FromHours(23))];
    options.RegisterAdditionalServices = builder =>
    {
        builder.Services.AddMediator(opts =>
        {
            opts.PipelineBehaviors = [typeof(UserValidatorBehaviour<,>), typeof(MessageValidatorBehaviour<,>), typeof(DatabaseHandlerBehaviour<,>)];
            opts.ServiceLifetime = ServiceLifetime.Scoped;
        });
    };
});
