//! Give an idle miner time to start moving. If it stays idle, prefer another
//! visible ore cell before retrying the same destination.

const RETRY_FRAMES: i32 = 150;
const SAME_CELL_FRAMES: i32 = 450;

#[derive(Clone, Copy)]
struct Assignment {
    miner: i64,
    cell: i64,
    issued: i32,
}

pub(crate) struct HarvestOrders {
    assignments: [Assignment; 32],
    last_search: i64,
}

impl HarvestOrders {
    pub(crate) const fn new() -> Self {
        Self {
            last_search: 0,
            assignments: [Assignment {
                miner: 0,
                cell: 0,
                issued: 0,
            }; 32],
        }
    }

    // Visit eligible miners in handle order and wrap after the last one.
    // A search without visible ore consumes a turn, just like a successful one.
    pub(crate) fn prefer(&self, miner: i64, best: i64, now: i32) -> bool {
        let rank = |id| (id <= self.last_search, id);
        (best == 0 || rank(miner) < rank(best)) && self.ready(miner, now)
    }

    pub(crate) fn begin_search(&mut self, miner: i64, now: i32) -> Option<i64> {
        self.last_search = miner;
        self.avoid(miner, now)
    }

    fn ready(&self, miner: i64, now: i32) -> bool {
        !self
            .assignments
            .iter()
            .any(|a| a.miner == miner && now.saturating_sub(a.issued) < RETRY_FRAMES)
    }

    fn avoid(&self, miner: i64, now: i32) -> Option<i64> {
        self.assignments
            .iter()
            .find(|a| a.miner == miner && now.saturating_sub(a.issued) < SAME_CELL_FRAMES)
            .map(|a| a.cell)
    }

    pub(crate) fn sent(&mut self, miner: i64, cell: i64, now: i32) {
        let slot = self
            .assignments
            .iter_mut()
            .min_by_key(|a| (a.miner != miner, a.miner != 0, a.issued))
            .unwrap();
        *slot = Assignment {
            miner,
            cell,
            issued: now,
        };
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn an_idle_miner_cannot_block_the_next_one() {
        let mut orders = HarvestOrders::new();
        orders.sent(10, 50, 100);
        assert!(!orders.ready(10, 249));
        assert!(orders.ready(11, 101));
        assert!(orders.ready(10, 250));
        assert_eq!(orders.avoid(10, 250), Some(50));
        assert_eq!(orders.avoid(10, 550), None);
        orders.sent(10, 51, 560);
        assert_eq!(orders.avoid(10, 710), Some(51));
    }

    #[test]
    fn unsuccessful_searches_rotate_and_keep_the_last_destination() {
        let mut orders = HarvestOrders::new();
        let pick = |orders: &HarvestOrders, frame| {
            [15, 12, 25].into_iter().fold(0, |best, miner| {
                if orders.prefer(miner, best, frame) {
                    miner
                } else {
                    best
                }
            })
        };
        orders.sent(12, 52, 100);
        for (time, expected) in [(250, 12), (265, 15), (280, 25), (295, 12)] {
            let miner = pick(&orders, time);
            assert_eq!(miner, expected);
            assert_eq!(
                orders.begin_search(miner, time),
                (miner == 12).then_some(52)
            );
        }
    }

    #[test]
    fn a_full_table_replaces_the_oldest_order() {
        let mut orders = HarvestOrders::new();
        for miner in 1..=33 {
            orders.sent(miner, miner + 100, miner as i32);
        }
        assert!(orders.ready(1, 34));
        assert!(!orders.ready(2, 34));
        assert!(!orders.ready(33, 34));
    }
}
