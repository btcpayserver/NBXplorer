using NBitcoin;
using NBXplorer.Backend;
using NBXplorer.Controllers;
using NBXplorer.Models;
using System;
using System.Threading.Tasks;
using Xunit;

namespace NBXplorer.Tests
{
	public class AssetMoneyTests
	{
		[Fact]
		public void BitcoinAmountsRespectExplicitAssetIds()
		{
			var btc = new NBXplorerNetworkProvider(ChainName.Regtest).GetBTC();
			Assert.Equal(Money.Satoshis(42), btc.ReadMoney(string.Empty, 42));
			Assert.Equal(new AssetMoney(uint256.One, 42), btc.ReadMoney(uint256.One.ToString(), 42));
		}

		[Fact]
		public void LiquidKeepsQuantityWhenTheAssetIdIsMalformed()
		{
			var liquid = new NBXplorerNetworkProvider(ChainName.Regtest).GetLBTC();
			var amount = Assert.IsType<AssetMoney>(liquid.ReadMoney("invalid", 42));
			Assert.Equal(NBXplorerNetwork.UnknownAssetMoney.AssetId, amount.AssetId);
			Assert.Equal(42, amount.Quantity);
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public async Task LiquidPreservesAssetsFromReceiptToSpend(bool hasAssetId)
		{
			using var tester = RepositoryTester.Create(false, cryptoCode: "LBTC");
			var repo = tester.Repository;
			var address = new Key().PubKey.GetAddress(ScriptPubKeyType.Segwit, repo.Network.NBitcoinNetwork);
			await repo.Track(address);
			var source = new AddressTrackedSource(address);
			var context = new TrackedSourceContext { Network = repo.Network, Repository = repo, TrackedSource = source };
			var controller = new CommonRoutesController(repo.ConnectionFactory, null, null);
			await using var db = await repo.ConnectionFactory.CreateConnectionHelper(repo.Network);
			var received = RandomUtils.GetUInt256();
			var amount = new AssetMoney(hasAssetId ? uint256.One : NBXplorerNetwork.UnknownAssetMoney.AssetId, 42);
			// A plain Money value is stored with an empty asset_id.
			IMoney stored = hasAssetId ? amount : Money.Satoshis(42);
			Assert.True(await db.FetchMatches(new MatchQuery([], [new(received, 0, address.ScriptPubKey, stored)]), default));
			await repo.CommitMatches(db.Connection);

			var utxos = (await controller.GetUTXOs(context)).As<UTXOChanges>();
			Assert.Equal(amount, Assert.Single(utxos.Unconfirmed.UTXOs).Value);
			var balance = (await controller.GetBalance(context)).As<GetBalanceResponse>();
			Assert.Equal(amount, Assert.Single(Assert.IsType<MoneyBag>(balance.Available)));
			var receipt = Assert.Single(await repo.GetTransactions(GetTransactionQuery.Create(source, received)));
			Assert.Equal(amount, Assert.Single(receipt.MatchedOutputs).Value);

			var spent = RandomUtils.GetUInt256();
			Assert.True(await db.FetchMatches(new MatchQuery([new(spent, 0, received, 0)], []), default));
			await repo.CommitMatches(db.Connection);
			var tx = Assert.Single(await repo.GetTransactions(GetTransactionQuery.Create(source, spent)));
			Assert.Equal(amount, Assert.Single(tx.MatchedInputs).Value);
		}

		[Fact]
		public void RejectsDivisibilityThatOverflowsScale()
		{
			var assetId = uint256.One;

			Assert.Throws<OverflowException>(() => new AssetMoney(assetId, 1.0m, 10));
			Assert.Throws<OverflowException>(() => new AssetMoney(assetId, 1L).ToDecimal(10));
		}

		[Fact]
		public void SupportsBitcoinStyleDivisibility()
		{
			var assetId = uint256.One;
			var amount = new AssetMoney(assetId, 1.23456789m, 8);

			Assert.Equal(123456789L, amount.Quantity);
			Assert.Equal(1.23456789m, amount.ToDecimal(8));
		}
	}
}
