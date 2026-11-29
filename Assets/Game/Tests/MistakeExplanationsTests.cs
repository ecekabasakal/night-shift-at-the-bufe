using System;
using NUnit.Framework;

namespace NightShift.Tests
{
    // The line that tells the player why a decision was wrong: the notebook number of the broken rule,
    // the customer's reason, and what to do instead.
    public class MistakeExplanationsTests
    {
        private GameData data;

        [SetUp]
        public void LoadData()
        {
            data = TestData.Load();
        }

        private CustomerData Customer(string id)
        {
            CustomerData c = Array.Find(data.Customers, x => x.id == id);
            Assert.That(c, Is.Not.Null, id);
            return c;
        }

        [Test]
        public void RuleNumber_IsThePositionInTheNotebook()
        {
            for (int i = 0; i < data.Rules.Length; i++)
            {
                Assert.That(MistakeExplanations.RuleNumber(data, data.Rules[i].id), Is.EqualTo(i + 1), data.Rules[i].id);
            }
            Assert.That(MistakeExplanations.RuleNumber(data, ""), Is.EqualTo(0));
            Assert.That(MistakeExplanations.RuleNumber(data, "r99_missing"), Is.EqualTo(0));
        }

        [Test]
        public void FakeBekci_SaysRule3_AndThatYouShouldHaveRefused()
        {
            Assert.That(MistakeExplanations.FeedbackLine(data, Customer("c10_bekci_fake")),
                Is.EqualTo("Rule 3: No whistle. You should have refused."));
            Assert.That(MistakeExplanations.ListLine(data, Customer("c10_bekci_fake")), Is.EqualTo("Rule 3: No whistle."));
        }

        [Test]
        public void TheCat_AdvisesCatFood()
        {
            Assert.That(MistakeExplanations.FeedbackLine(data, Customer("c07_cat")),
                Does.StartWith("Rule 5: ").And.EndWith(data.Get("ui.shouldSpecial")));
        }

        [Test]
        public void ACustomerWithoutARule_SaysNoRule_AndThatYouShouldHaveSold()
        {
            CustomerData student = Customer("c01_student");
            Assert.That(student.ruleId, Is.Empty);
            Assert.That(MistakeExplanations.FeedbackLine(data, student),
                Is.EqualTo("No rule: " + data.Get("cust.c01_student.mistake") + " You should have sold."));
        }

        [Test]
        public void EveryLine_NamesTheCustomersRuleNumber()
        {
            foreach (CustomerData c in data.Customers)
            {
                string line = MistakeExplanations.ListLine(data, c);
                int rule = MistakeExplanations.RuleNumber(data, c.ruleId);
                string expectedStart = rule > 0 ? "Rule " + rule + ": " : "No rule: ";
                Assert.That(line, Does.StartWith(expectedStart), c.id);
                Assert.That(MistakeExplanations.FeedbackLine(data, c), Does.StartWith(line), c.id);
            }
        }
    }
}
