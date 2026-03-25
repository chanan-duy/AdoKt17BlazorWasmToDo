using System.Text.Json;
using AdoKt17BlazorWasmToDo.Dto;
using Microsoft.JSInterop;

namespace AdoKt17BlazorWasmToDo.Services;

public class TaskManagerService
{
	private const string StorageKey = "ado.todo.tasks";
	private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

	private readonly IJSRuntime _jsRuntime;
	private readonly ILogger<TaskManagerService> _logger;

	public TaskManagerService(IJSRuntime jsRuntime, ILogger<TaskManagerService> logger)
	{
		_jsRuntime = jsRuntime;
		_logger = logger;
	}

	public async Task<List<TaskDto>> GetAllTasks()
	{
		var tasks = await ReadTasks();
		return tasks
			.OrderBy(x => x.Id)
			.ToList();
	}

	public async Task<bool> AddTask(string? title, string? category)
	{
		if (string.IsNullOrWhiteSpace(title) || title.Length > 80)
		{
			_logger.LogWarning("Validation failed while adding task: invalid title");
			return false;
		}

		if (string.IsNullOrWhiteSpace(category) || category.Length > 50)
		{
			_logger.LogWarning("Validation failed while adding task: invalid category");
			return false;
		}

		var tasks = await ReadTasks();
		var nextId = tasks.Count == 0 ? 1 : tasks.Max(x => x.Id) + 1;

		tasks.Add(new TaskDto
		{
			Id = nextId,
			Title = title.Trim(),
			Category = category.Trim(),
			CreatedAt = DateTime.UtcNow,
			IsDone = false,
		});

		await SaveTasks(tasks);
		return true;
	}

	public async Task<bool> ToggleTaskStatus(int id)
	{
		var tasks = await ReadTasks();
		var task = tasks.FirstOrDefault(x => x.Id == id);
		if (task is null)
		{
			_logger.LogWarning("Task {TaskId} was not found for toggle", id);
			return false;
		}

		var updatedTasks = tasks
			.Select(x => x.Id == id ? x with { IsDone = !x.IsDone } : x)
			.ToList();

		await SaveTasks(updatedTasks);
		return true;
	}

	public async Task<bool> RemoveTask(int id)
	{
		var tasks = await ReadTasks();
		var removed = tasks.RemoveAll(x => x.Id == id) > 0;
		if (!removed)
		{
			_logger.LogWarning("Task {TaskId} was not found for removal", id);
			return false;
		}

		await SaveTasks(tasks);
		return true;
	}

	private async Task<List<TaskDto>> ReadTasks()
	{
		var json = await _jsRuntime.InvokeAsync<string?>("todoStorage.get", StorageKey);
		if (string.IsNullOrWhiteSpace(json))
		{
			return [];
		}

		try
		{
			return JsonSerializer.Deserialize<List<TaskDto>>(json, SerializerOptions) ?? [];
		}
		catch (JsonException exception)
		{
			_logger.LogWarning(exception, "Stored tasks could not be deserialized. Resetting task list");
			await SaveTasks([]);
			return [];
		}
	}

	private Task SaveTasks(List<TaskDto> tasks)
	{
		var json = JsonSerializer.Serialize(tasks, SerializerOptions);
		return _jsRuntime.InvokeVoidAsync("todoStorage.set", StorageKey, json).AsTask();
	}
}
