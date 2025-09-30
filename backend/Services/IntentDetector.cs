// backend/Services/IntentDetector.cs
using System.Text.RegularExpressions;

public class IntentDetector
{
	public List<IFeature> PickFeatures(ParsedSpec spec, IEnumerable<IFeature> all)
		=> all.Where(f => f.Match(spec)).ToList();
}
