namespace Schedule.BLL.DTO;

public class CreateClassroomDTO
{
    public string Number { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public int Capacity { get; set; }
}
