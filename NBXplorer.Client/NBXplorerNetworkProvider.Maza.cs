using NBitcoin;

namespace NBXplorer
{
	public partial class NBXplorerNetworkProvider
	{
		private void InitMaza(ChainName networkType)
		{
			// Regtest only until the upstream network dependency and native acceptance are complete.
			if (networkType != ChainName.Regtest)
				return;
			Add(new NBXplorerNetwork(NBitcoin.Maza.MazaNetworks.Instance, networkType)
			{
				CoinType = new KeyPath("13'")
			});
		}
	}
}
