namespace dev.Interface
{
    public interface IToClientObject<out TClientObject>
    {
        TClientObject ToClientObject();
    }
}