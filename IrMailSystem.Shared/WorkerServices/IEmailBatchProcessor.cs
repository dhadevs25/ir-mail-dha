namespace IrMailSystem.Shared.WorkerServices;

public interface IEmailBatchProcessor
{
    /// <summary>
    /// Xử lý một <b>khoảng theo Id</b> (bao gồm cả fromId và toId) của CampaignExecutionDetails.
    /// Cách này an toàn đồng thời hơn so với Skip/Take.
    /// </summary>
    /// <param name="executionId">ID của CampaignExecution</param>
    /// <param name="fromId">Id bắt đầu (inclusive)</param>
    /// <param name="toId">Id kết thúc (inclusive)</param>
    /// <param name="cancellationToken">Token huỷ</param>
    Task ProcessExecutionRangeAsync(int executionId, int fromId, int toId, CancellationToken cancellationToken);

    /// <summary>
    /// [Compat] Xử lý theo <b>skip/take</b>. Nên ưu tiên <see cref="ProcessExecutionRangeAsync"/> để tránh lỗi cạnh tranh.
    /// </summary>
    /// <param name="executionId">ID của CampaignExecution</param>
    /// <param name="skip">Số bản ghi bỏ qua</param>
    /// <param name="take">Số bản ghi lấy</param>
    /// <param name="cancellationToken">Token huỷ</param>
    [Obsolete("Use ProcessExecutionRangeAsync (ID-range) thay cho skip/take để an toàn đồng thời hơn.")]
    Task ProcessExecutionBatchAsync(int executionId, int skip, int take, CancellationToken cancellationToken);
}
