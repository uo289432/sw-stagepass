from locust import LoadTestShape


class ConstantLoadTest(LoadTestShape):
    time_limit = 180
    user_count = 30
    spawn_rate = 3

    def tick(self):
        if self.get_run_time() >= self.time_limit:
            return None
        return self.user_count, self.spawn_rate
