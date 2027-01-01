using NBitcoin;
using Xunit;

namespace NBXplorer.Tests
{
	public class MazaNetworkTests
	{
		[Fact]
		public void MazaIsOnlyRegisteredOnRegtest()
		{
			Assert.Null(new NBXplorerNetworkProvider(ChainName.Mainnet).GetFromCryptoCode("MAZA"));
			Assert.Null(new NBXplorerNetworkProvider(ChainName.Testnet).GetFromCryptoCode("MAZA"));
			var network = new NBXplorerNetworkProvider(ChainName.Regtest).GetFromCryptoCode("MAZA");
			Assert.NotNull(network);
			Assert.Equal("MAZA", network.CryptoCode);
			Assert.Equal(new KeyPath("13'"), network.CoinType);
			Assert.Equal(uint256.Parse("57939ce0a96bf42965fee5956528a456d0edfb879b8bd699bcbb4786d27b979d"), network.NBitcoinNetwork.GetGenesis().GetHash());
			Assert.NotNull(network.DerivationStrategyFactory);
		}
	}
}
