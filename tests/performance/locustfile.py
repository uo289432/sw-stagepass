from locust import HttpUser, between

from fan_workflow import FanWorkflow
from visitor_workflow import VisitorWorkflow


class VisitorUser(HttpUser):
    weight = 3
    tasks = [VisitorWorkflow]
    wait_time = between(1, 3)


class FanUser(HttpUser):
    weight = 1
    tasks = [FanWorkflow]
    wait_time = between(1, 3)