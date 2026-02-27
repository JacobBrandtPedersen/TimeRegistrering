namespace TimeKiosk.Api.Dtos;

public sealed record SwitchRequest(string EmployeeNo, string ProdOrderNo, string OperationNo);