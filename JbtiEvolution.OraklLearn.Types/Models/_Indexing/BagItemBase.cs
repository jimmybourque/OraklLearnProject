using System.Security.Cryptography;
using System.Text;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public abstract class BagItemBase
    {
        private static readonly MD5 _md5 = MD5.Create();

        public string BagHash { get; private set; } = "";

        protected void CalculateBagHash(Type type)
        {
            BagHash = "";

            string json = JsonTool.From(this, type);
            byte[] hash = _md5.ComputeHash(Encoding.UTF8.GetBytes(json));

            BagHash = Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
