#addin "nuget:?package=xunit.v3.assert&version=4.0.4"

// Usings
using Xunit;

public class Record
{
        public static Exception Exception(Action action)
        {
           if (action == null)
            {
                throw new ArgumentNullException("action");
            }

            try
            {
                action();
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }
}