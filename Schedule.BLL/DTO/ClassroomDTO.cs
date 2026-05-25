namespace Schedule.BLL.DTO;

public class ClassroomDTO
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public int Capacity { get; set; }
}
