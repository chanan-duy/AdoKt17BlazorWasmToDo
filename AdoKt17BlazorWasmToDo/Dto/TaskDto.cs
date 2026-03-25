namespace AdoKt17BlazorWasmToDo.Dto;

public record TaskDto
{
	public required int Id { get; init; }
	public required string Title { get; init; }
	public required string Category { get; init; }
	public required bool IsDone { get; init; }
	public required DateTime CreatedAt { get; init; }
}
