namespace NightShift
{
    // Why a decision was wrong, in one line, from strings.json:
    //   feedback line  "Rule 3: No whistle. You should have refused."  (dialogue box, after a wrong decision)
    //   list line      "Rule 3: No whistle."                           (lost endings: one line per mistake)
    // The rule number is the rule's position in the notebook (rules.json order, from 1).
    // Customers without a ruleId use ui.mistakeNoRule instead of a number.
    public static class MistakeExplanations
    {
        public const string RuleFormatKey = "ui.mistakeRule";     // {0} rule number, {1} reason
        public const string NoRuleFormatKey = "ui.mistakeNoRule"; // {0} reason
        public const string ListHeadingKey = "ui.mistakesHeading";

        public static string ReasonKey(CustomerData customer)
        {
            return "cust." + customer.id + ".mistake";
        }

        // What the player should have done instead: ui.shouldSell / ui.shouldRefuse / ui.shouldSpecial.
        public static string AdviceKey(CustomerData customer)
        {
            switch (customer.correctAction)
            {
                case "refuse": return "ui.shouldRefuse";
                case "special": return "ui.shouldSpecial";
                default: return "ui.shouldSell";
            }
        }

        // 1-based position of the rule in the notebook; 0 when the customer has no rule or it is unknown.
        public static int RuleNumber(GameData data, string ruleId)
        {
            if (string.IsNullOrEmpty(ruleId)) return 0;
            for (int i = 0; i < data.Rules.Length; i++)
            {
                if (data.Rules[i].id == ruleId) return i + 1;
            }
            return 0;
        }

        public static string ListLine(GameData data, CustomerData customer)
        {
            string reason = data.Get(ReasonKey(customer));
            int rule = RuleNumber(data, customer.ruleId);
            return rule > 0
                ? string.Format(data.Get(RuleFormatKey), rule, reason)
                : string.Format(data.Get(NoRuleFormatKey), reason);
        }

        public static string FeedbackLine(GameData data, CustomerData customer)
        {
            return ListLine(data, customer) + " " + data.Get(AdviceKey(customer));
        }
    }
}
