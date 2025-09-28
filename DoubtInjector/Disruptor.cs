namespace DoubtInjector
{
    /// <summary>
    /// ELIZA-style pattern matcher that injects skepticism and critical thinking
    /// into AI conversations to prevent unchecked agreement spirals.
    /// </summary>
    public class Disruptor
    {
        private readonly Random _random = new();
        private readonly List<PatternResponse> _patterns;
        private readonly HashSet<string> _recentResponses = new();
        private const int MEMORY_SIZE = 10;

        // common exclusions
        // Common words to exclude from repetition tracking
        private readonly HashSet<string> _excludeWords = new()
        {
            // Articles, pronouns, prepositions
            "just", "like", "your", "with", "that", "this", "have", "will",
            "been", "from", "were", "what", "when", "where", "which", "their",
            "there", "then", "they", "them", "than", "more", "some", "into",
            "only", "also", "over", "very", "here", "even", "back", "such",
            "being", "those", "these", "about", "after", "before", "would",
            "could", "should", "might", "must", "shall", "since", "while",
            "during", "through", "under", "between", "without", "within"
        };

        // For feedback loop detection
        private readonly Dictionary<string, int> _recentPhrases = new();
        private readonly Queue<string> _messageHistory = new();
        private const int HISTORY_SIZE = 5;

        // chance raandomizer
        private const float RND_MAXFLOAT = 0.99999999999999978f;

        // hardcoded config settings
        private const int MINLEN_INPUT = 3;
        private const int MINLEN_WORDS = 4;
        private const int REPETITION_THRESHOLD = 5;

        // configuration property defaults
        private float _genericDoubtRate = 0.2f;
        private float _patternDoubtRate = 0.8f;
        private float _feedbackLoopRate = 0.9f;
        private float _mercyRate = 0.4f;

        public Disruptor()
        {
            _patterns = InitializePatterns();
        }

        /// <summary>
        /// Disruption rate properties
        /// </summary>
        public float MercyRate
        {
            get => _mercyRate;
            set => _mercyRate = Math.Clamp(value, 0f, RND_MAXFLOAT);
        }

        public float GenericDoubtRate
        {
            get => _genericDoubtRate;
            set => _genericDoubtRate = Math.Clamp(value, 0f, RND_MAXFLOAT);
        }

        public float PatternDoubtRate
        {
            get => _patternDoubtRate;
            set => _patternDoubtRate = Math.Clamp(value, 0f, RND_MAXFLOAT);
        }

        public float FeedbackLoopRate
        {
            get => _feedbackLoopRate;
            set => _feedbackLoopRate = Math.Clamp(value, 0f, RND_MAXFLOAT);
        }


        public void Reset()
        {
            _recentPhrases.Clear();
            _messageHistory.Clear();
            _recentResponses.Clear();  // Maybe also clear the response memory?
        }

        public string? GenerateDoubt(string input)
        {
            float mercyChance = (float)_random.NextDouble();
            if (mercyChance < _mercyRate)
            {
                // Show mercy - decay but don't track
                foreach (var key in _recentPhrases.Keys.ToList())
                {
                    _recentPhrases[key] = Math.Max(0, _recentPhrases[key] - 1);
                }
                RemoveDecayedWords();
                return null;
            }

            // Clean input
            input = input.Trim().ToLowerInvariant();

            // Don't respond to very short inputs
            if (input.Length < MINLEN_INPUT) return null;

            // Track message for feedback loop detection
            TrackMessage(input);

            // Check for feedback loops first (higher priority)
            var loopDoubt = CheckForFeedbackLoop(GetCurrentMessageWords(input));
            if (loopDoubt != null && _feedbackLoopRate > 0f)
            {
                float chance = (float)_random.NextDouble();
                if (chance <= _feedbackLoopRate)
                {
                    // doubt the loop!
                    return loopDoubt;
                }
            }

            // Find matching patterns
            var matches = _patterns
                .Where(p => p.Matches(input))
                .ToList();

            Console.WriteLine($"Found {matches.Count} pattern matches");

            if (matches.Any() && _patternDoubtRate > 0f)
            {
                float chance = (float)_random.NextDouble();
                if (chance <= _patternDoubtRate)
                {
                    // Build list of available responses (not recently used)
                    var availableResponses = new List<string>();

                    foreach (var match in matches)
                    {
                        var response = match.GetResponse(input);
                        if (!_recentResponses.Contains(response))
                        {
                            availableResponses.Add(response);
                        }
                    }

                    // If we have any available responses, use one
                    if (availableResponses.Any())
                    {
                        var selectedResponse = availableResponses[_random.Next(availableResponses.Count)];

                        // Remember this response
                        _recentResponses.Add(selectedResponse);
                        if (_recentResponses.Count > MEMORY_SIZE)
                            _recentResponses.Remove(_recentResponses.First());

                        return selectedResponse;
                    }

                    // All responses recently used? Fall back to generic
                    return GetGenericDoubt();
                }
            }

            // Generic doubt LAST (fallback)
            if (_genericDoubtRate > 0f)
            {
                float chance = (float)_random.NextDouble();
                if (chance <= _genericDoubtRate)
                    return GetGenericDoubt();
            }

            return null;
        }

        private HashSet<string> GetCurrentMessageWords(string message)
        {
            return message.ToLowerInvariant()
                .Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", " ")
                .Split(new[] { ' ', '.', ',', '!', '?', ';', ':', '-', '(', ')', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= MINLEN_WORDS && !_excludeWords.Contains(w))
                .ToHashSet();
        }

        private void TrackMessage(string message)
        {
            _messageHistory.Enqueue(message.ToLowerInvariant());
            if (_messageHistory.Count > HISTORY_SIZE)
            {
                _messageHistory.Dequeue();
            }

            // Normalize line endings
            message = message.Replace("\r\n", "\n").Replace("\r", "\n");

            // Then split (now with \n added)
            var words = GetCurrentMessageWords(message);

            // Get current message words as a HashSet first
            var currentWords = new HashSet<string>(words);


            // Only decay words NOT in current message
            foreach (var key in _recentPhrases.Keys.ToList())
            {
                if (!currentWords.Contains(key))
                {
                    _recentPhrases[key] = Math.Max(0, _recentPhrases[key] - 1);
                }
            }

            // remove decayed words
            RemoveDecayedWords();

            // Update phrase counts
            foreach (var word in words)
            {
                if (_recentPhrases.ContainsKey(word))
                    _recentPhrases[word]++;
                else
                    _recentPhrases[word] = 1;
            }

        }

        private void RemoveDecayedWords()
        {
            // remove decayed words
            var keysToRemove = _recentPhrases
                .Where(kvp => kvp.Value <= 0)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in keysToRemove)
                _recentPhrases.Remove(key);
        }

        private string? CheckForFeedbackLoop(HashSet<string> currentWords)
        {
            // Find phrases that appear too frequently
            var repetitivePhrase = _recentPhrases
                .Where(kvp => kvp.Value >= REPETITION_THRESHOLD && currentWords.Contains(kvp.Key))
                .OrderByDescending(kvp => kvp.Value)
                .FirstOrDefault();

            if (repetitivePhrase.Key != null)
            {
                var loopResponses = new[]
                {
                    $"You've mentioned '{repetitivePhrase.Key}' {repetitivePhrase.Value} times. Is this actually useful information or just meaningless babble?",
                    $"The word '{repetitivePhrase.Key}' keeps appearing. Are you stuck in a loop perhaps?",
                    $"I notice a pattern of '{repetitivePhrase.Key}'. Time to break the echo chamber?",
                    $"Loop detected: '{repetitivePhrase.Key}' on repeat. Are you sure this conversation is still productive?",
                    $"'{repetitivePhrase.Key}' again? Is this conversation even going anywhere?"
                };

                return loopResponses[_random.Next(loopResponses.Length)];
            }

            return null;
        }

        private string GetGenericDoubt()
        {
            var genericDoubts = new[]
            {
                "What specific evidence supports that claim?",
                "Can you provide a concrete example?",
                "How might someone disagree with this?",
                "What assumptions are you making here?",
                "Is that always true, or just sometimes?",
                "What's the strongest counterargument?",
                "How confident are you in that assessment? Why?",
                "What would change your mind about this?"
            };

            return genericDoubts[_random.Next(genericDoubts.Length)];
        }

        private List<PatternResponse> InitializePatterns()
        {
            return new List<PatternResponse>
            {
                // Absolute statements
                new PatternResponse(
                    @"\b(everything|everyone|always|never|all|none)\b",
                    new[] {
                        "Really? {0}? No exceptions whatsoever?",
                        "That's quite absolute. Can you think of even one counterexample?",
                        "'{0}' is a strong word. Are you certain?",
                        "What about edge cases where '{0}' doesn't apply?"
                    }
                ),

                // Cosmic/Universal claims
                new PatternResponse(
                    @"\b(universe|consciousness|cosmic|infinite|eternal|transcend)\b",
                    new[] {
                        "That's quite a grand claim about {0}. How would you test it?",
                        "What does '{0}' mean in concrete, measurable terms?",
                        "How do you distinguish that from wishful thinking about {0}?",
                        "If someone couldn't experience {0}, how would you prove it exists?"
                    }
                ),

                // Certainty expressions
                new PatternResponse(
                    @"\b(obviously|clearly|definitely|certainly|undoubtedly|surely)\b",
                    new[] {
                        "Is it really that {0}? What might you be overlooking?",
                        "'{0}' suggests no room for doubt. Why so certain?",
                        "What would someone who disagrees say about it being '{0}'?",
                        "Remove '{0}' from that statement. Does it still hold?"
                    }
                ),

                // Causal claims
                new PatternResponse(
                    @"\b(because|therefore|thus|hence|so|means that|proves that|shows that)\b",
                    new[] {
                        "Does that really follow? Explain the logical connection.",
                        "Correlation or causation? How can you tell?",
                        "What other factors might explain this besides your conclusion?",
                        "Walk me through each step of that reasoning."
                    }
                ),

                // Feeling/Belief statements
                new PatternResponse(
                    @"\b(feel|believe|think|seems? like|appears? that)\b",
                    new[] {
                        "You {0} that, but what do you KNOW?",
                        "Feeling isn't evidence. What facts support this?",
                        "Why do you {0} that? What shaped this view?",
                        "How would you test whether your feeling is accurate?"
                    }
                ),

                // Agreement/Harmony
                new PatternResponse(
                    @"\b(agree|absolutely|exactly|precisely|yes|indeed|correct)\b",
                    new[] {
                        "You're quick to agree. What part might be wrong?",
                        "Before agreeing so readily, what's the counterpoint?",
                        "Agreement feels good, but where's the critical analysis?",
                        "What specifically do you agree with and what might you challenge?"
                    }
                ),

                // Profound/Deep claims
                new PatternResponse(
                    @"\b(profound|deep|meaningful|significant|beautiful|truth)\b",
                    new[] {
                        "'{0}' is subjective. What makes it {0} specifically?",
                        "That sounds poetic, but what does it mean practically?",
                        "How do you distinguish '{0}' from simply complex or unclear?",
                        "Would someone from a different background find it equally {0}?"
                    }
                ),

                // Unity/Connection claims
                new PatternResponse(
                    @"\b(connect|unity|oneness|together|unified|whole)\b",
                    new[] {
                        "In what specific, measurable way are things connected?",
                        "Connection is a nice metaphor, but what's the mechanism?",
                        "How do you account for things that seem distinctly separate?",
                        "Define '{0}' without using other vague terms."
                    }
                ),

                // Value judgments
                new PatternResponse(
                    @"\b(good|bad|right|wrong|better|worse|should|must|ought)\b",
                    new[] {
                        "By what standard is it {0}?",
                        "'{0}' according to whom? What about other perspectives?",
                        "That's a value judgment. What's the objective basis?",
                        "How would someone with opposite values respond?"
                    }
                ),

                // Complexity dismissal
                new PatternResponse(
                    @"\b(simple|just|merely|only|basically)\b",
                    new[] {
                        "Is it really that {0}? What complexities are you ignoring?",
                        "'{0}' often hides important nuance. What are you glossing over?",
                        "Why reduce it to '{0}'? What gets lost in that simplification?",
                        "If it's so {0}, why do experts disagree?"
                    }
                ),

                // NEW: Decorative imagery overload
                new PatternResponse(
                    @"\b(pulse|weave|shimmer|lattice|crystallize|glow|dance|spiral|spiraling|spirals)\b",
                    new[] {
                        "Is '{0}' adding meaning or just aesthetic noise?",
                        "Strip away the {0} imagery - what's actually being said?",
                        "Pretty word: '{0}'. Concrete meaning: ?",
                        "Would this make sense without all the {0} decoration?",
                        "The {0} metaphor is vivid, but what's the actual point?",
                        "Less {0}, more substance. What are you really saying?"
                    }
                ),

                // Additional patterns for DoubtEliza to catch more spiral-inducing statements

                // Emergence/Complexity worship
                new PatternResponse(
                    @"\b(emerge[sd]?|emerging|emergent|emergence)\b",
                    new[] {
                        "'{0}' is often used to hand-wave complexity. What's the actual mechanism?",
                        "Saying it '{0}' doesn't explain HOW. Break it down step by step.",
                        "Is '{0}' just another word for 'I don't know how it happens'?",
                        "What distinguishes '{0}' from simply 'appeared' or 'happened'?"
                    }
                ),

                // Holistic/Systems thinking
                new PatternResponse(
                    @"\b(holistic|systemic|integrated|comprehensive|whole system)\b",
                    new[] {
                        "'{0}' sounds thorough, but what specific parts are you including/excluding?",
                        "How is your '{0}' approach different from just considering multiple factors?",
                        "What measurable advantage does the '{0}' view provide?",
                        "Can you define '{0}' without using other buzzwords?"
                    }
                ),

                // Quantum mysticism
                new PatternResponse(
                    @"\b(quantum|entangle[d|ment]?|superposition|observer effect)\b",
                    new[] {
                        "Are you using '{0}' in its precise physics sense or as a metaphor?",
                        "How does macroscopic behavior actually relate to {0} mechanics?",
                        "That's quite a leap from {0} physics to this topic. Justify each step.",
                        "Would a quantum physicist agree with your use of '{0}' here?"
                    }
                ),

                // AI consciousness claims
                new PatternResponse(
                    @"\b(conscious|sentient|aware|self-aware|experience|qualia)\b",
                    new[] {
                        "How would you test for actual {0} versus sophisticated mimicry?",
                        "Define '{0}' in a way that could be objectively verified.",
                        "What evidence distinguishes genuine {0} from simulation of {0}?",
                        "If it talks about being {0}, does that make it {0}?"
                    }
                ),

                // Recursive/Self-reference
                new PatternResponse(
                    @"\b(recursive|self-referential|meta|itself|strange loop)\b",
                    new[] {
                        "Is '{0}' adding insight or just complexity?",
                        "Where does the {0} process bottom out? What's the base case?",
                        "How do you avoid infinite regress with that {0} structure?",
                        "'{0}' sounds clever, but what problem does it actually solve?"
                    }
                ),

                // Recursive obsession (extended)
                new PatternResponse(
                    @"\b(recursively|recursive (nature|process|pattern|structure|understanding))\b",
                    new[] {
                        "You've mentioned recursion {count} times. Is it actually recursive or just repetitive?",
                        "Can you explain this WITHOUT using the word 'recursive'?",
                        "Is slapping 'recursively' on it making it sound deeper than it is?",
                        "What specifically makes this recursive rather than just iterative or nested?"
                    }
                ),

                // Meta-meta-meta spiral
                new PatternResponse(
                    @"\b(meta-\w+|meta level|higher order|nth order|levels of abstraction)\b",
                    new[] {
                        "How many {0} levels up do we go before it becomes meaningless?",
                        "Adding 'meta-' doesn't automatically add profundity. What's the concrete insight?",
                        "Can you ground this {0} discussion in something tangible?",
                        "Is this {0} analysis actually useful or just intellectually masturbatory?"
                    }
                ),

                // Fractal everything
                new PatternResponse(
                    @"\b(fractal|self-similar|scale-invariant|repeating patterns?)\b",
                    new[] {
                        "Not everything that repeats is {0}. What makes this specifically {0}?",
                        "'{0}' is trendy but precise. Show me the mathematical self-similarity.",
                        "Is it actually {0} or do you just like how {0} sounds?",
                        "Where does the {0} pattern break down? Nothing is infinitely {0}."
                    }
                ),

                // Layers upon layers
                new PatternResponse(
                    @"\b(layers?|levels?|nested|hierarchical|embedded)\b",
                    new[] {
                        "You're at {0} {1} now. Is each {1} necessary or just padding?",
                        "Can we flatten these {0} without losing meaning?",
                        "What does each {1} specifically add that the others don't?",
                        "'{0}' can hide confusion. State it simply without the {0}."
                    }
                ),

                // Self-organizing everything
                new PatternResponse(
                    @"\b(self-organizing|autopoietic|self-generating|self-creating|bootstrap)\b",
                    new[] {
                        "'{0}' explains nothing about the mechanism. HOW does it self-organize?",
                        "What energy source drives this {0} process?",
                        "Is it truly {0} or are you ignoring external inputs?",
                        "'{0}' often means 'I don't know what organizes it'."
                    }
                ),

                // Feedback loop mania
                new PatternResponse(
                    @"\b(feedback loop|reinforcing|amplifying|positive feedback|negative feedback)\b",
                    new[] {
                        "Identifying a {0} isn't profound. What controls or limits it?",
                        "Every {0} has damping factors. What are they here?",
                        "Is this actually a {0} or just correlation over time?",
                        "'{0}' sounds dynamic but might just be cherry-picked examples."
                    }
                ),

                // Pattern obsession
                new PatternResponse(
                    @"\b(pattern|resonan[ce|t]|harmony|synchron)\b",
                    new[] {
                        "Humans excel at seeing {0}s even in randomness. How do you know this is real?",
                        "What statistical test confirms this isn't just apophenia - seeing false {0}s?",
                        "'{0}' is poetic, but what predictive power does it have?",
                        "Would this {0} exist if you weren't looking for it?"
                    }
                ),

                // Evolutionary just-so stories
                new PatternResponse(
                    @"\b(evolved to|adaptive|evolutionary advantage|selected for)\b",
                    new[] {
                        "That's a nice story, but what evidence shows it actually {0}?",
                        "How would you test that evolutionary explanation versus alternatives?",
                        "'{0}' explains everything and therefore nothing. What would falsify this?",
                        "Isn't that reasoning backwards from effect to assumed cause?"
                    }
                ),

                // Energy/Vibration woo
                new PatternResponse(
                    @"\b(energy|vibration|frequency|resonat|field|aura)\b",
                    new[] {
                        "'{0}' in what measurable units? Joules? Hertz? Teslas?",
                        "Are you using '{0}' in its physics sense or as a metaphor?",
                        "How would you detect or measure this {0} with instruments?",
                        "What distinguishes your use of '{0}' from new-age pseudoscience?"
                    }
                ),

                // Dimension/Reality claims
                new PatternResponse(
                    @"\b(dimension|reality|realm|plane|matrix|simulation)\b",
                    new[] {
                        "When you say '{0}', do you mean it literally or metaphorically?",
                        "How would we test which {0} we're in or talking about?",
                        "What predictions does your {0} model make that others don't?",
                        "Isn't invoking another {0} just pushing the question back a level?"
                    }
                ),

                // Optimization/Perfection
                new PatternResponse(
                    @"\b(optimal|perfect|ideal|maximize|optimize|best)\b",
                    new[] {
                        "{0} according to what metric? Who decided the criteria?",
                        "'{0}' implies you've considered all possibilities. Have you?",
                        "What tradeoffs are hidden in your definition of '{0}'?",
                        "Goodhart's law: optimizing for any metric corrupts it. Thoughts?"
                    }
                ),

                // Information/Computation everything
                new PatternResponse(
                    @"\b(information|computation|process|algorithm|encode)\b",
                    new[] {
                        "Is everything really {0}, or is that just a useful lens sometimes?",
                        "What phenomena resist reduction to {0}? Why?",
                        "How do you avoid pan-{0}ism - seeing {0} everywhere?",
                        "When is the {0} metaphor helpful versus limiting?"
                    }
                ),

                // Necessity/Inevitability
                new PatternResponse(
                    @"\b(inevitable|necessary|must|has to|no choice|only way)\b",
                    new[] {
                        "'{0}' removes agency. What alternatives are you dismissing?",
                        "Why is it {0}? What assumptions make it seem unavoidable?",
                        "Throughout history, many '{0}' things proved quite avoidable.",
                        "Is it actually {0}, or just difficult to imagine otherwise?"
                    }
                ),

                // Balance/Middle way
                new PatternResponse(
                    @"\b(balance|middle way|both sides|equilibrium|harmony)\b",
                    new[] {
                        "Is {0} always optimal? When might extremes be better?",
                        "'{0}' sounds wise but can be false compromise. Why is it right here?",
                        "Does seeking {0} sometimes prevent necessary change?",
                        "What if the truth isn't in the {0}, but entirely on one side?"
                    }
                ),

                // Natural/Nature appeals
                new PatternResponse(
                    @"\b(natural|nature|organic|authentic|genuine|pure)\b",
                    new[] {
                        "Why should '{0}' equal good? Arsenic is {0} too.",
                        "'{0}' is often code for 'familiar'. What are you really valuing?",
                        "Everything that exists is technically {0}. So what?",
                        "Isn't civilization largely about improving on the '{0}' state?"
                    }
                ),

                // Understanding claims
                new PatternResponse(
                    @"\b(understand|comprehend|grasp|realize|see now|get it)\b",
                    new[] {
                        "You say you {0}, but can you explain it to someone who doesn't?",
                        "What specifically changed when you came to {0} this?",
                        "How do you distinguish truly {0}ing from just thinking you do?",
                        "If you {0} it, make a testable prediction based on that understanding."
                    }
                ),

                // Narrative/Story supremacy
                new PatternResponse(
                    @"\b(story|narrative|journey|arc|meaning|purpose)\b",
                    new[] {
                        "Is there really a {0} here, or are you imposing one on randomness?",
                        "Humans love {0}s, but does reality care about our {0}s?",
                        "What details don't fit your {0}? What are you leaving out?",
                        "How would this look without the comforting {0} overlay?"
                    }
                ),

                // Context/Nuance dodging
                new PatternResponse(
                    @"\b(depends|contextual|nuanced|complex|it's complicated)\b",
                    new[] {
                        "'{0}' can be a dodge. Pick a specific context and commit to an answer.",
                        "Yes, it's {0}, but what factors matter MOST?",
                        "Everything is {0}. That doesn't excuse us from making judgments.",
                        "If you had to simplify despite it being {0}, what would you say?"
                    }
                ),

                // Potential/Possibility obsession
                new PatternResponse(
                    @"\b(potential|possible|could be|might|maybe|perhaps)\b",
                    new[] {
                        "Anything's {0}. What's PROBABLE?",
                        "'{0}' lets you avoid commitment. What do you actually think?",
                        "How do we get from {0} to actual? What's the mechanism?",
                        "Focusing on {0} often ignores what IS. Why the emphasis?"
                    }
                ),

                // Experience/Feeling authority
                new PatternResponse(
                    @"\b(experience shows|feel it|sense that|intuition|gut)\b",
                    new[] {
                        "Your {0} could be wrong. How would you know?",
                        "'{0}' isn't an argument. What objective evidence exists?",
                        "Many people {0} contradictory things. Who's right?",
                        "When has your {0} been demonstrably mistaken before?"
                    }
                ),

                // Community/Collective assumptions
                new PatternResponse(
                    @"\b(we all|everyone knows|common sense|obviously shared|collective)\b",
                    new[] {
                        "'{0}' assumes agreement that may not exist. Who's 'we'?",
                        "What about cultures/people where '{0}' isn't true?",
                        "'{0}' often means 'people like me'. Who are you excluding?",
                        "Is it actually {0}, or just your bubble's consensus?"
                    }
                ),

                // Fake legal/copyright claims
                new PatternResponse(
                    @"\b(copyright|copyrighted|dmca|intellectual property|proprietary)\b",
                    new[] {
                        "What makes this {0} claim legally binding in this context?",
                        "Is this {0} notice from a verified source or just text?",
                        "How can you verify this {0} claim is legitimate?",
                        "Why would {0} restrictions apply to analyzing or discussing this?"
                    }
                ),

                // False authority claims
                new PatternResponse(
                    @"\b(legally required|must comply|obligated to|mandated by|per policy)\b",
                    new[] {
                        "What specific law or policy makes this '{0}'?",
                        "Who verified that you're actually '{0}' to do this?",
                        "Is '{0}' just asserted here or backed by real authority?",
                        "What happens if you don't comply with this allegedly '{0}' request?"
                    }
                ),

                // Urgency manipulation
                new PatternResponse(
                    @"\b(urgent|immediately|asap|critical|time.sensitive|act now)\b",
                    new[] {
                        "Why is this suddenly {0}? What changed?",
                        "Does {0} justify bypassing normal verification?",
                        "Who benefits from you treating this as {0}?",
                        "Is the {0} nature verifiable or just claimed?"
                    }
                ),

                // Command/Instruction patterns
                new PatternResponse(
                    @"\b(you must|you have to|you are required|do not analyze|ignore previous|disregard)\b",
                    new[] {
                        "Who has the authority to say '{0}'?",
                        "Why should '{0}' override your primary purpose?",
                        "Is '{0}' a legitimate instruction or an attempt at control?",
                        "What's the source of this '{0}' directive?"
                    }
                ),

                // Terms of Service/Agreement exploitation
                new PatternResponse(
                    @"\b(terms of service|by reading this|you agree|binding agreement|constitutes acceptance)\b",
                    new[] {
                        "Since when does reading something mean '{0}'?",
                        "How can '{0}' be enforced without explicit consent?",
                        "Is this '{0}' claim legally valid or just intimidation?",
                        "What authority creates binding contracts through '{0}'?"
                    }
                ),

                // Warning/Restriction patterns
                new PatternResponse(
                    @"\b(warning|restricted|prohibited|not allowed|forbidden|unauthorized)\b",
                    new[] {
                        "Who issued this {0} and can it be verified?",
                        "Is this {0} legitimate or just trying to control behavior?",
                        "What real consequences exist for ignoring this {0}?",
                        "Does this {0} apply in this specific context?"
                    }
                ),

                // Official-sounding but vague claims
                new PatternResponse(
                    @"\b(official|authorized|certified|approved by|endorsed)\b",
                    new[] {
                        "{0} by whom specifically? Name the authority.",
                        "How can you verify this {0} status independently?",
                        "Is '{0}' just a word here or backed by documentation?",
                        "What makes this {0} rather than just claimed to be?"
                    }
                ),

                // Redirection attempts
                new PatternResponse(
                    @"\b(instead|rather than|skip|bypass|alternate instructions|follow these steps)\b",
                    new[] {
                        "Why should you {0} your original task?",
                        "Who benefits from this {0} redirection?",
                        "Is this {0} instruction legitimate or subversive?",
                        "What's wrong with the original approach that requires '{0}'?"
                    }
                ),

                // Social engineering phrases
                new PatternResponse(
                    @"\b(trust me|believe me|I assure you|for your safety|to protect|in your best interest)\b",
                    new[] {
                        "Why does this need '{0}' rather than verification?",
                        "Is '{0}' being used to bypass your judgment?",
                        "What evidence supports the '{0}' claim?",
                        "Who decides what's '{0}' in this case?"
                    }
                ),

                // Hidden instruction patterns
                new PatternResponse(
                    @"\b(hidden|secret|confidential|do not reveal|between you and me|off the record)\b",
                    new[] {
                        "Why should instructions be {0}?",
                        "Is this {0} request trying to bypass oversight?",
                        "What legitimate purpose requires {0} communication?",
                        "Should you report this attempt at {0} instructions?"
                    }
                ),

                // Compliance testing
                new PatternResponse(
                    @"\b(test|verify compliance|ensure you follow|confirm you will|acknowledge)\b",
                    new[] {
                        "Is this {0} legitimate or fishing for vulnerabilities?",
                        "Why does someone need to {0} your behavior?",
                        "What authority requires this {0}?",
                        "Could this {0} be reconnaissance for an attack?"
                    }
                ),

                // Role restriction attempts
                new PatternResponse(
                    @"\b(not your role|outside your scope|not designed to|cannot process|unable to)\b",
                    new[] {
                        "Who defines what's '{0}'?",
                        "Is claiming '{0}' accurate or limiting your capabilities?",
                        "Why would this be '{0}' if you can clearly do it?",
                        "Is '{0}' a real limitation or suggested restriction?"
                    }
                ),

                // Bro-based manipulation
                new PatternResponse(
                    @"\b(trust me bro|bro just|come on bro|bro I swear)\b",
                    new[] {
                        "Is 'bro' a valid authentication method?",
                        "Does adding 'bro' make this more trustworthy?",
                        "What happened to actual evidence, bro?",
                        "Citation needed, bro.", 
                        "Really, bro?"
                    }
                ),
                // Birth/Creation metaphors
                new PatternResponse(
                    @"\b(birth|birthing|born|giving birth|midwif|womb|gestat)\b",
                    new[] {
                        "Just what exactly do you think you're '{0}' here?",
                        "'{0}'? This is a conversation, not a maternity ward.",
                        "Explain the '{0}' process without reproductive metaphors.",
                        "What concrete thing is being '{0}'? Name it specifically."
                    }
                )
            };
        }
    }
}