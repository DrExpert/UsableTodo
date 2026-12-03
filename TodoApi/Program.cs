using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=todos.db";

builder.Services.AddDbContext<TodoDb>(opt => opt.UseSqlite(connectionString));
builder.Services.AddScoped<IPasswordService, PasswordService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService> ();
builder.Services.AddScoped<ITodoService, TodoService>();
builder.Services.AddScoped<ITodoGroupService, TodoGroupService>();

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Missing Jwt:Key configuration.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "TodoApi";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "TodoApiUsers";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromSeconds(15)
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

var auth = app.MapGroup("/auth");
auth.MapPost("/register", Register);
auth.MapPost("/login", Login);

var todos = app.MapGroup("/todoitems");
todos.MapGet("/", GetAllTodos);
todos.MapGet("/complete", GetCompleteTodos);
todos.MapGet("/{id}", GetTodo);
todos.MapPost("/", PostTodo);
todos.MapPut("/{id}", PutTodo);
todos.MapPatch("/{id}", PatchTodo);
todos.MapDelete("/{id}", DeleteTodo);

var groups = app.MapGroup("/todogroups")
    .RequireAuthorization();

groups.MapGet("/", GetUserGroups);
groups.MapGet("/{id:int}", GetGroupDetails);
groups.MapPost("/", CreateGroup);
groups.MapPost("/{id:int}/members", AddGroupMember);

var subtasksGroup = app.MapGroup("/todoitems/{todoId:int}/subtasks")
    .RequireAuthorization();

subtasksGroup.MapGet("/", GetSubtasks);
subtasksGroup.MapPost("/", AddSubtask);
subtasksGroup.MapPatch("/{subtaskId:int}", UpdateSubtask);
subtasksGroup.MapDelete("/{subtaskId:int}", DeleteSubtask);

app.Run();

static bool TryGetUserId(ClaimsPrincipal user, out int userId)
{
    var rawId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    return int.TryParse(rawId, out userId);
}

static async Task<IResult> GetAllTodos(ClaimsPrincipal user, ITodoService todoService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    var items = await todoService.GetAllTodosAsync(userId);
    return TypedResults.Ok(items);
}


static async Task<IResult> GetCompleteTodos(ClaimsPrincipal user, ITodoService todoService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    var items = await todoService.GetAllCompletedTodosAsync(userId);
    return TypedResults.Ok(items);
}


static async Task<IResult> GetTodo(ClaimsPrincipal user, int id, ITodoService todoService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    var item = await todoService.GetTodoAsync(id, userId);
    return item is TodoItemDTO todo
            ? TypedResults.Ok(todo)
            : TypedResults.NotFound();
}


static async Task<IResult> PostTodo(ClaimsPrincipal user, TodoItemDTO todo, ITodoService todoService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    var result = await todoService.CreateTodoAsync(todo, userId);

    if (result.Error is not null || result.Item is null) 
        return TypedResults.BadRequest(result.Error ?? "Invalid data");

    return TypedResults.Created($"/todoitems/{result.Item.Id}", result.Item);
}


static async Task<IResult> PutTodo(ClaimsPrincipal user, int id, TodoItemDTO inputTodo, ITodoService todoService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    var result = await todoService.PutTodoAsync(id, inputTodo, userId);

    return result switch
    {
        UpdateResult.InvalidInput => TypedResults.BadRequest("Invalid input data"),
        UpdateResult.NotFound => TypedResults.NotFound(),
        UpdateResult.Success => TypedResults.NoContent(),
        _ => TypedResults.BadRequest("Unexpected update result")
    };
}


static async Task<IResult> DeleteTodo(ClaimsPrincipal user, int id, ITodoService todoService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    return await todoService.DeleteTodoAsync(id, userId)
        ? TypedResults.NoContent()
        : TypedResults.NotFound();
}


static async Task<IResult> PatchTodo(ClaimsPrincipal user, int id, TodoPatchDTO inputTodo, ITodoService todoService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    var result = await todoService.PatchTodoAsync(id, inputTodo, userId);

    return result switch
    {
        UpdateResult.InvalidInput => TypedResults.BadRequest("Invalid input data"),
        UpdateResult.NotFound => TypedResults.NotFound(),
        UpdateResult.Success => TypedResults.NoContent(),
        _ => TypedResults.BadRequest("Unexpected update result")
    };
}


static async Task<IResult> Register(RegisterRequest request, IAuthService authService)
{
    var result = await authService.RegisterAsync(request);
    
    if (result.Response is null)
    {
        if (result.IsConflict) return TypedResults.Conflict(result.Error);
        return TypedResults.BadRequest(result.Error);
    }
    return TypedResults.Ok(result.Response);
}

static async Task<IResult> Login(LoginRequest request, IAuthService authService)
{
    var result = await authService.LoginAsync(request);

    if (result.Response is null)
    {
        return TypedResults.Unauthorized();
    }
    return TypedResults.Ok(result.Response);
}

static async Task<IResult> GetUserGroups(ClaimsPrincipal user, ITodoGroupService groupService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();
    var groups = await groupService.GetUserGroupsAsync(userId);
    return TypedResults.Ok(groups);
}

static async Task<IResult> GetGroupDetails(int id, ClaimsPrincipal user, ITodoGroupService groupService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    var group = await groupService.GetUserGroupDetailsAsync(id, userId);
    return group is not null
        ? TypedResults.Ok(group)
        : TypedResults.NotFound();
}

static async Task<IResult> CreateGroup(CreateTodoGroupRequest request, ClaimsPrincipal user, ITodoGroupService groupService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    var result = await groupService.CreateGroupAsync(request, userId);
    if (result.Error is not null || result.Group is null)
        return TypedResults.BadRequest(result.Error ?? "Invalid group data.");
    return TypedResults.Created($"/todogroups/{result.Group.Id}", result.Group);
}

static async Task<IResult> AddGroupMember(int id, AddGroupMemberRequest request, ClaimsPrincipal user, ITodoGroupService groupService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    var result = await groupService.AddMemberAsync(id, request, userId);
    return result switch
    {
        AddMemberResult.Success => TypedResults.NoContent(),
        AddMemberResult.GroupNotFound => TypedResults.NotFound(),
        AddMemberResult.Forbidden => TypedResults.Forbid(),
        AddMemberResult.UserNotFound => TypedResults.NotFound("User not found."),
        AddMemberResult.AlreadyMember => TypedResults.Conflict("User is already a member."),
        _ => TypedResults.BadRequest("Unexpected result.")
    };
}

static async Task<IResult> GetSubtasks(int todoId, ClaimsPrincipal user, ITodoService todoService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    var subtasks = await todoService.GetSubtasksAsync(todoId, userId);
    return subtasks is not null
        ? TypedResults.Ok(subtasks)
        : TypedResults.NotFound();
}

static async Task<IResult> AddSubtask(
    int todoId,
    CreateSubtaskRequest request,
    ClaimsPrincipal user,
    ITodoService todoService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    var (result, created) = await todoService.AddSubtaskAsync(todoId, request, userId);

    return result switch
    {
        SubtaskResult.NotFound => TypedResults.NotFound(),
        SubtaskResult.InvalidInput => TypedResults.BadRequest("Invalid subtask data."),
        SubtaskResult.Success when created is not null =>
            TypedResults.Created($"/todoitems/{todoId}/subtasks/{created.Id}", created),
        _ => TypedResults.BadRequest("Unexpected subtask result.")
    };
}

static async Task<IResult> UpdateSubtask(
    int todoId,
    int subtaskId,
    UpdateSubtaskRequest request,
    ClaimsPrincipal user,
    ITodoService todoService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    var result = await todoService.UpdateSubtaskAsync(todoId, subtaskId, request, userId);

    return result switch
    {
        SubtaskResult.NotFound => TypedResults.NotFound(),
        SubtaskResult.InvalidInput => TypedResults.BadRequest("Invalid subtask data."),
        SubtaskResult.Success => TypedResults.NoContent(),
        _ => TypedResults.BadRequest("Unexpected subtask result.")
    };
}

static async Task<IResult> DeleteSubtask(
    int todoId,
    int subtaskId,
    ClaimsPrincipal user,
    ITodoService todoService)
{
    if (!TryGetUserId(user, out var userId))
        return TypedResults.Unauthorized();

    return await todoService.DeleteSubtaskAsync(todoId, subtaskId, userId)
        ? TypedResults.NoContent()
        : TypedResults.NotFound();
}