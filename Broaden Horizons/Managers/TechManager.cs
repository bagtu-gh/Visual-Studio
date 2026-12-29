using System;
using System.Collections.Generic;
using System.Linq;

namespace BroadenHorizons
{
    public class TechManager
    {
        private List<Tech> _techs;
        private int _globalScience;
        private int _currentResearch = -1;
        private MessageManager _messageManager;

        public TechManager(List<Tech> techs, int startingScience, MessageManager messageManager)
        {
            _techs = techs;
            _globalScience = startingScience;
            _messageManager = messageManager;
        }

        /// <summary>Handles a tech click from the tech tree screen.</summary>
        public void HandleTechClick(int techId)
        {
            Tech t = _techs[techId];
            if (!t.CanResearchTech(_techs, _globalScience)) return;

            if (_currentResearch == -1)
            {
                _messageManager.Show($"Start researching {t.Name}?", MessageType.Confirm, yes =>
                {
                    if (yes)
                    {
                        t.IsInProgress = true;
                        _currentResearch = techId;
                        // The initial cost is only paid once: resuming a started tech is free
                        if (t.ResearchProgress == 0)
                            _globalScience -= t.MinScience;
                    }
                }, "CONFIRMATION");
            }
            else
            {
                Tech current = _techs[_currentResearch];
                _messageManager.Show($"Switch research from {current.Name} to {t.Name}?\nProgress on {current.Name} will be kept.", MessageType.Confirm, yes =>
                {
                    if (yes)
                    {
                        current.IsInProgress = false;
                        t.IsInProgress = true;
                        _currentResearch = techId;
                        if (t.ResearchProgress == 0)
                            _globalScience -= t.MinScience;
                    }
                }, "RESEARCH CONFIRMATION");
            }
        }

        /// <summary>Starts researching without asking, for players with no interface.</summary>
        public void StartResearch(int techId)
        {
            Tech tech = _techs[techId];
            if (_currentResearch != -1 || !tech.CanResearchTech(_techs, _globalScience)) return;

            tech.IsInProgress = true;
            _currentResearch = techId;
            if (tech.ResearchProgress == 0)
                _globalScience -= tech.MinScience;
        }

        /// <summary>Processes tech research during end turn.</summary>
        public void ProcessTurnResearch(int scienceProduced, List<string> summaryMessages, out bool techResearchedThisTurn)
        {
            techResearchedThisTurn = false;
            _globalScience += (_currentResearch != -1) ? (int)Math.Ceiling(scienceProduced / 2.0) : scienceProduced;

            if (_currentResearch >= 0)
            {
                Tech t = _techs[_currentResearch];
                t.ResearchProgress += scienceProduced;

                if (t.ResearchProgress >= t.Cost)
                {
                    t.IsResearched = true;
                    t.IsInProgress = false;
                    techResearchedThisTurn = true;

                    string msg = $"Technology researched: {t.Name}\nYou have unlocked: {Tech.GetItemsUnlockedByTech(t.ID)}{Tech.GetBonusesUnlockedByTech(t.ID)}";
                    summaryMessages.Add(msg);
                    _currentResearch = -1;
                }
            }
        }

        public bool HasAvailableTechs() => Tech.HasTechTreeActions(_techs, _globalScience);

        public int GlobalScience
        {
            get => _globalScience;
            set => _globalScience = value;
        }

        public int CurrentResearch
        {
            get => _currentResearch;
            set => _currentResearch = value;
        }

        public List<Tech> Techs => _techs;
    }
}