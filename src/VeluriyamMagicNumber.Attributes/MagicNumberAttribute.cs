namespace VeluriyamMagicNumber;

/// <summary>
/// 标记方法参数表示某个 Terraria ID 类型中的常量值。
/// </summary>
/// <remarks>
/// 该特性只提供分析器所需的元数据，不会改变参数在游戏中的运行行为。
/// </remarks>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class MagicNumberAttribute : Attribute
{
    /// <summary>
    /// 获取参数所表示的 ID 常量所在类型。
    /// </summary>
    public Type IdType { get; }

    /// <summary>
    /// 初始化 <see cref="MagicNumberAttribute"/> 的新实例。
    /// </summary>
    /// <param name="idType">参数所表示的 ID 常量所在类型。</param>
    public MagicNumberAttribute(Type idType)
    {
        IdType = idType;
    }
}
