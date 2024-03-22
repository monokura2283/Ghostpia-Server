namespace dev.Interface
{
    public interface IClientObject<out TOut>
    {
        TOut ToClientObject();
    }
}