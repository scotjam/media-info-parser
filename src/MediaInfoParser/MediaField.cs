namespace MediaInfoTools
{
    /// <summary>One "Name : Value" line of a section.</summary>
    /// <param name="Name">The label as the report prints it, for example "Language". Labels can repeat within a section.</param>
    /// <param name="Value">The value exactly as the report printed it.</param>
    public sealed record MediaField(string Name, string Value);
}
