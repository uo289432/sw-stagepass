from locust import LoadTestShape


class StressTest(LoadTestShape):
    time_limit = 210
    initial_load = 50
    step_time = 30
    step_load = 50
    spawn_rate = 5

    def tick(self):
        run_time = self.get_run_time()
        if run_time >= self.time_limit:
            return None

        users = self.initial_load + int(run_time // self.step_time) * self.step_load
        return users, self.spawn_rate