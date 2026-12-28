namespace DataLens
{
    internal enum MissingValueAction
    {
        Keep,
        FillWithMedianOrMode,
        RemoveRows
    }

    internal enum OutlierAction
    {
        Keep,
        CapAtFences,
        RemoveRows
    }
}
