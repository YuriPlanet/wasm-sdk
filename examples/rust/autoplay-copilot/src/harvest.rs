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

pub(crate) struct HarvestOrders([Assignment; 32]);

impl HarvestOrders {
    pub(crate) const fn new() -> Self {
        Self(
            [Assignment {
                miner: 0,
                cell: 0,
                issued: 0,
            }; 32],
        )
    }

    pub(crate) fn ready(&self, miner: i64, now: i32) -> bool {
        !self
            .0
            .iter()
            .any(|a| a.miner == miner && now.saturating_sub(a.issued) < RETRY_FRAMES)
    }

    pub(crate) fn avoid(&self, miner: i64, now: i32) -> Option<i64> {
        self.0
            .iter()
            .find(|a| a.miner == miner && now.saturating_sub(a.issued) < SAME_CELL_FRAMES)
            .map(|a| a.cell)
    }

    pub(crate) fn sent(&mut self, miner: i64, cell: i64, now: i32) {
        let slot = self
            .0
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
