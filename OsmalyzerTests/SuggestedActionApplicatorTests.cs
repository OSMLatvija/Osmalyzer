using NUnit.Framework;

namespace Osmalyzer.Tests;

[TestFixture]
public class SuggestedActionApplicatorTests
{
    [Test]
    public void TestApply_FilteredSubset_Throws()
    {
        // Arrange

        OsmData masterData = new OsmData();
        OsmNode node = masterData.CreateNewNode(new OsmCoord(56, 24));
        OsmData subset = masterData.Filter(new IsNode());

        List<SuggestedAction> changes = [ new OsmSetValueSuggestedAction(OsmElement.OsmElementType.Node, node.Id, "name", "Test") ];

        // Act & Assert

        // Edits would be recorded in the master's history, so unwinding the subset wouldn't undo them
        InvalidOperationException? exception = Assert.Throws<InvalidOperationException>(() => SuggestedActionApplicator.Apply(subset, changes, true));
        Assert.That(exception!.Message, Does.Contain("master"));
        Assert.That(node.GetValue("name"), Is.Null);
    }
}
