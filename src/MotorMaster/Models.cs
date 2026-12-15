namespace MotorMaster;

public sealed record ServiceWork(int Id, string Name, decimal Price, decimal Hours);
public sealed record WorkOrder(int Id, string Customer, string Vehicle, string Priority, DateTime CreatedAt);
